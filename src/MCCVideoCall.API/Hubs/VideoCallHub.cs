using Microsoft.AspNetCore.SignalR;

namespace MCCVideoCall.API.Hubs;

public class VideoCallHub : Hub
{
    private readonly ILogger<VideoCallHub> _logger;

    public VideoCallHub(ILogger<VideoCallHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("SignalR client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("SignalR client disconnected: {ConnectionId}, Error: {Error}",
            Context.ConnectionId, exception?.Message);

        var sessionId = Context.GetHttpContext()?.Request.Query["callSessionId"].FirstOrDefault();
        if (!string.IsNullOrEmpty(sessionId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, sessionId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinCallGroup(string callSessionId, string participantId, string participantType)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, callSessionId);
        _logger.LogInformation("{ParticipantType} {ParticipantId} joined SignalR group for session {CallSessionId}",
            participantType, participantId, callSessionId);

        await Clients.Group(callSessionId).SendAsync("UserJoinedGroup", new
        {
            callSessionId,
            participantId,
            participantType,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task LeaveCallGroup(string callSessionId, string participantId, string participantType)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, callSessionId);
        _logger.LogInformation("{ParticipantType} {ParticipantId} left SignalR group for session {CallSessionId}",
            participantType, participantId, callSessionId);

        await Clients.Group(callSessionId).SendAsync("UserLeftGroup", new
        {
            callSessionId,
            participantId,
            participantType,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task SendHeartbeat(string callSessionId, string participantId, string participantType)
    {
        _logger.LogDebug("Heartbeat received: {ParticipantId} in {CallSessionId}", participantId, callSessionId);
        await Clients.Group(callSessionId).SendAsync("PeerHeartbeat", new
        {
            callSessionId,
            participantId,
            participantType,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task SendSignal(string callSessionId, string targetParticipantId, string signalData)
    {
        _logger.LogDebug("Signal forwarded to {TargetParticipantId} in {CallSessionId}", targetParticipantId, callSessionId);
        await Clients.OthersInGroup(callSessionId).SendAsync("ReceiveSignal", new
        {
            senderConnectionId = Context.ConnectionId,
            callSessionId,
            signalData,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task SendChatMessage(string callSessionId, string message, string senderId, string senderType, string? senderName)
    {
        _logger.LogDebug("Chat message from {SenderId} in {CallSessionId}", senderId, callSessionId);
        await Clients.Group(callSessionId).SendAsync("ChatMessageReceived", new
        {
            callSessionId,
            senderId,
            senderType,
            senderName,
            message,
            messageType = "Text",
            sentAt = DateTime.UtcNow
        });
    }

    public async Task NotifyTyping(string callSessionId, string participantId, string participantType, bool isTyping)
    {
        await Clients.OthersInGroup(callSessionId).SendAsync("UserTyping", new
        {
            callSessionId,
            participantId,
            participantType,
            isTyping,
            timestamp = DateTime.UtcNow
        });
    }

    public async Task NotifyRecordingEvent(string callSessionId, string eventType, string recordedBy)
    {
        await Clients.OthersInGroup(callSessionId).SendAsync("RecordingEvent", new
        {
            callSessionId,
            eventType,
            recordedBy,
            timestamp = DateTime.UtcNow
        });
    }
}
