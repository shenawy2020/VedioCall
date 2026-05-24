using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using MCCVideoCall.API.BackgroundServices;
using MCCVideoCall.API.Data;
using MCCVideoCall.API.Hubs;
using MCCVideoCall.API.Middleware;
using MCCVideoCall.API.Providers;
using MCCVideoCall.API.Repositories;
using MCCVideoCall.API.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .WriteTo.Console()
    .WriteTo.File("logs/videocall-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddDbContext<VideoCallDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrEmpty(connectionString))
    {
        options.UseInMemoryDatabase("VideoCallDb");
    }
    else
    {
        options.UseSqlServer(connectionString, sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
        });
    }
});

var jwtKey = builder.Configuration["Jwt:Key"] ?? "VideoCallModuleDefaultJwtKey-ChangeInProduction-32Bytes!";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "MCCVideoCall",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "MCCVideoCall",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration["Cors:AllowedOrigins"] ?? "http://localhost:4200";

    options.AddPolicy("AllowSpecific", policy =>
    {
        if (allowedOrigins == "*")
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            policy.WithOrigins(allowedOrigins.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        }
    });
});

var videoProvider = builder.Configuration["VideoCall:Provider"]?.ToLower() ?? "mock";
switch (videoProvider)
{
    case "twilio":
        builder.Services.AddScoped<IVideoCallProvider, TwilioVideoProvider>();
        break;
    case "agora":
        builder.Services.AddScoped<IVideoCallProvider, AgoraVideoProvider>();
        break;
    default:
        builder.Services.AddScoped<IVideoCallProvider, MockVideoCallProvider>();
        break;
}

builder.Services.AddScoped<IVideoCallRepository, VideoCallRepository>();
builder.Services.AddScoped<IVideoCallTokenService, VideoCallTokenService>();
builder.Services.AddScoped<IExternalSystemValidator, ExternalSystemValidator>();
builder.Services.AddScoped<IVideoCallNotificationService, VideoCallNotificationService>();
builder.Services.AddScoped<IVideoCallService, VideoCallService>();
builder.Services.AddScoped<IRecordingService, RecordingService>();
builder.Services.AddScoped<IChatService, ChatService>();

builder.Services.AddHostedService<SessionExpiryBackgroundService>();
builder.Services.AddHostedService<ParticipantHeartbeatMonitorService>();

builder.Services.AddSignalR();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "MCC Video Call API",
        Version = "v1",
        Description = "Healthcare Video Call Module - API for creating and managing video call sessions between doctors and patients."
    });

    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Rate limiting configured in nginx for production. Enable here if not using reverse proxy:
// builder.Services.AddRateLimiter(options =>
// {
//     options.AddFixedWindowLimiter("videoCallPolicy", config =>
//     {
//         config.PermitLimit = 100;
//         config.Window = TimeSpan.FromMinutes(1);
//         config.QueueProcessingOrder = System.Threading.RateLimiting.QueueProcessingOrder.OldestFirst;
//         config.QueueLimit = 10;
//     });
// });

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseVideoCallExceptionHandling();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "MCC Video Call API v1");
});

// app.UseHttpsRedirection(); // Disabled - nginx handles HTTPS in Docker
app.UseCors("AllowSpecific");
app.UseAuthentication();
app.UseAuthorization();
// app.UseRateLimiter(); // Enable after configuring rate limiter above

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    timestamp = DateTime.UtcNow,
    version = "1.0.0",
    provider = videoProvider.ToUpper()
}));

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<VideoCallDbContext>();
    try
    {
        db.Database.EnsureCreated();
    }
    catch (Exception ex)
    {
        var initLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        initLogger.LogWarning(ex, "Database initialization skipped - will retry on first request");
    }
}

app.MapControllers();
app.MapHub<VideoCallHub>("/hubs/videocall");

app.MapFallbackToFile("index.html");

var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("MCC Video Call API starting...");
logger.LogInformation("Video Provider: {Provider}", videoProvider.ToUpper());

app.Run();
