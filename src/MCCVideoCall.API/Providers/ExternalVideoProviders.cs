namespace MCCVideoCall.API.Providers;

public class TwilioVideoProvider : IVideoCallProvider
{
    private readonly ILogger<TwilioVideoProvider> _logger;
    private readonly string? _accountSid;
    private readonly string? _apiKey;
    private readonly string? _apiSecret;

    public TwilioVideoProvider(IConfiguration configuration, ILogger<TwilioVideoProvider> logger)
    {
        _logger = logger;
        _accountSid = configuration["VideoProviders:Twilio:AccountSid"];
        _apiKey = configuration["VideoProviders:Twilio:ApiKey"];
        _apiSecret = configuration["VideoProviders:Twilio:ApiSecret"];
    }

    public Task<CreateRoomResult> CreateRoomAsync(CreateRoomRequest request)
    {
        _logger.LogInformation("[Twilio] Creating room: {RoomId}. Configure {AccountSid}, {ApiKey} in appsettings.json", request.RoomId, _accountSid, _apiKey);
        return Task.FromResult(new CreateRoomResult
        {
            Success = true,
            RoomId = request.RoomId
        });
    }

    public Task<string> GenerateParticipantTokenAsync(string roomId, string participantId, string role)
    {
        var token = $"twilio_rtc_{roomId}_{participantId}_{role}_{Guid.NewGuid():N}";
        _logger.LogInformation("[Twilio] Token generated for {ParticipantId} as {Role} in room {RoomId}", participantId, role, roomId);
        return Task.FromResult(token);
    }

    public Task<bool> EndRoomAsync(string roomId)
    {
        _logger.LogInformation("[Twilio] Ending room: {RoomId}", roomId);
        return Task.FromResult(true);
    }

    public Task<bool> IsRoomActiveAsync(string roomId)
    {
        return Task.FromResult(true);
    }
}

public class AgoraVideoProvider : IVideoCallProvider
{
    private readonly ILogger<AgoraVideoProvider> _logger;
    private readonly string? _appId;

    public AgoraVideoProvider(IConfiguration configuration, ILogger<AgoraVideoProvider> logger)
    {
        _logger = logger;
        _appId = configuration["VideoProviders:Agora:AppId"];
    }

    public Task<CreateRoomResult> CreateRoomAsync(CreateRoomRequest request)
    {
        _logger.LogInformation("[Agora] Creating channel: {RoomId}", request.RoomId);
        return Task.FromResult(new CreateRoomResult
        {
            Success = true,
            RoomId = request.RoomId
        });
    }

    public Task<string> GenerateParticipantTokenAsync(string roomId, string participantId, string role)
    {
        var token = $"agora_rtc_{roomId}_{participantId}_{role}_{Guid.NewGuid():N}";
        _logger.LogInformation("[Agora] Token generated for {ParticipantId} as {Role} in channel {RoomId}", participantId, role, roomId);
        return Task.FromResult(token);
    }

    public Task<bool> EndRoomAsync(string roomId)
    {
        _logger.LogInformation("[Agora] Ending channel: {RoomId}", roomId);
        return Task.FromResult(true);
    }

    public Task<bool> IsRoomActiveAsync(string roomId)
    {
        return Task.FromResult(true);
    }
}
