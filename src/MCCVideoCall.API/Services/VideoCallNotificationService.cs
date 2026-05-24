using MCCVideoCall.API.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace MCCVideoCall.API.Services;

public interface IVideoCallNotificationService
{
    Task NotifyCallCreatedAsync(string callSessionId, string patientId, string doctorId);
    Task NotifyParticipantJoinedAsync(string callSessionId, string participantId, string participantType);
    Task NotifyParticipantLeftAsync(string callSessionId, string participantId, string participantType);
    Task NotifyCallStartedAsync(string callSessionId);
    Task NotifyCallEndedAsync(string callSessionId, string reason);
    Task NotifyCallRejectedAsync(string callSessionId, string rejectedBy);
    Task NotifyCallExpiredAsync(string callSessionId);
    Task NotifyConnectionLostAsync(string callSessionId, string participantId);
    Task SendParticipantHeartbeatAsync(string callSessionId, string participantId, string participantType);
}

public class VideoCallNotificationService : IVideoCallNotificationService
{
    private readonly IHubContext<VideoCallHub> _hubContext;
    private readonly ILogger<VideoCallNotificationService> _logger;

    public VideoCallNotificationService(IHubContext<VideoCallHub> hubContext, ILogger<VideoCallNotificationService> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task NotifyCallCreatedAsync(string callSessionId, string patientId, string doctorId)
    {
        _logger.LogInformation("SignalR: CallCreated -> {CallSessionId}", callSessionId);
        await _hubContext.Clients.Group(callSessionId).SendAsync("VideoCallCreated", new
        {
            callSessionId,
            patientId,
            doctorId,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifyParticipantJoinedAsync(string callSessionId, string participantId, string participantType)
    {
        _logger.LogInformation("SignalR: ParticipantJoined -> {ParticipantId} ({Type}) in {CallSessionId}",
            participantId, participantType, callSessionId);
        await _hubContext.Clients.Group(callSessionId).SendAsync("ParticipantJoined", new
        {
            callSessionId,
            participantId,
            participantType,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifyParticipantLeftAsync(string callSessionId, string participantId, string participantType)
    {
        _logger.LogInformation("SignalR: ParticipantLeft -> {ParticipantId} ({Type}) in {CallSessionId}",
            participantId, participantType, callSessionId);
        await _hubContext.Clients.Group(callSessionId).SendAsync("ParticipantLeft", new
        {
            callSessionId,
            participantId,
            participantType,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifyCallStartedAsync(string callSessionId)
    {
        _logger.LogInformation("SignalR: CallStarted -> {CallSessionId}", callSessionId);
        await _hubContext.Clients.Group(callSessionId).SendAsync("CallStarted", new
        {
            callSessionId,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifyCallEndedAsync(string callSessionId, string reason)
    {
        _logger.LogInformation("SignalR: CallEnded -> {CallSessionId}, Reason: {Reason}", callSessionId, reason);
        await _hubContext.Clients.Group(callSessionId).SendAsync("CallEnded", new
        {
            callSessionId,
            reason,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifyCallRejectedAsync(string callSessionId, string rejectedBy)
    {
        _logger.LogInformation("SignalR: CallRejected -> {CallSessionId}", callSessionId);
        await _hubContext.Clients.Group(callSessionId).SendAsync("CallRejected", new
        {
            callSessionId,
            rejectedBy,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifyCallExpiredAsync(string callSessionId)
    {
        _logger.LogInformation("SignalR: CallExpired -> {CallSessionId}", callSessionId);
        await _hubContext.Clients.Group(callSessionId).SendAsync("CallExpired", new
        {
            callSessionId,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifyConnectionLostAsync(string callSessionId, string participantId)
    {
        _logger.LogInformation("SignalR: ConnectionLost -> {ParticipantId} in {CallSessionId}", participantId, callSessionId);
        await _hubContext.Clients.Group(callSessionId).SendAsync("ConnectionLost", new
        {
            callSessionId,
            participantId,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task SendParticipantHeartbeatAsync(string callSessionId, string participantId, string participantType)
    {
        await _hubContext.Clients.Group(callSessionId).SendAsync("ParticipantHeartbeat", new
        {
            callSessionId,
            participantId,
            participantType,
            timestamp = DateTime.UtcNow
        });
    }
}
