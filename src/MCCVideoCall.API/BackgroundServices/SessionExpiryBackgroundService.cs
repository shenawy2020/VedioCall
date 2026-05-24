using MCCVideoCall.API.Services;

namespace MCCVideoCall.API.BackgroundServices;

public class SessionExpiryBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SessionExpiryBackgroundService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromMinutes(1);

    public SessionExpiryBackgroundService(IServiceProvider serviceProvider, ILogger<SessionExpiryBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Session expiry background service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var videoCallService = scope.ServiceProvider.GetRequiredService<IVideoCallService>();
                await videoCallService.ProcessExpiredSessionsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing expired sessions.");
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }
}

public class ParticipantHeartbeatMonitorService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ParticipantHeartbeatMonitorService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(30);

    public ParticipantHeartbeatMonitorService(IServiceProvider serviceProvider, ILogger<ParticipantHeartbeatMonitorService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Heartbeat monitor service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var repository = scope.ServiceProvider.GetRequiredService<Repositories.IVideoCallRepository>();
                var notificationService = scope.ServiceProvider.GetRequiredService<IVideoCallNotificationService>();

                var sessions = await repository.GetExpiredSessionsAsync();

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error monitoring heartbeats.");
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }
}
