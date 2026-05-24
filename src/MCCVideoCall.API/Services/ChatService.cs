using MCCVideoCall.API.DTOs;
using MCCVideoCall.API.Hubs;
using MCCVideoCall.API.Models;
using MCCVideoCall.API.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace MCCVideoCall.API.Services;

public interface IChatService
{
    Task<ApiResponse<ChatMessageResponse>> SendMessageAsync(SendChatMessageRequest request);
    Task<ApiResponse<List<ChatMessageResponse>>> GetMessagesAsync(string callSessionId, int page, int pageSize);
    Task<ApiResponse<object>> MarkReadAsync(string callSessionId, string participantId);
}

public class ChatService : IChatService
{
    private readonly IVideoCallRepository _repository;
    private readonly IHubContext<VideoCallHub> _hubContext;
    private readonly ILogger<ChatService> _logger;

    public ChatService(
        IVideoCallRepository repository,
        IHubContext<VideoCallHub> hubContext,
        ILogger<ChatService> logger)
    {
        _repository = repository;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task<ApiResponse<ChatMessageResponse>> SendMessageAsync(SendChatMessageRequest request)
    {
        var session = await _repository.GetByCallSessionIdAsync(request.CallSessionId);
        if (session == null)
            return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Session not found." };

        var terminalStatuses = new[] { CallStatus.Completed, CallStatus.Cancelled, CallStatus.Expired, CallStatus.Failed };
        if (terminalStatuses.Contains(session.Status))
            return new ApiResponse<ChatMessageResponse> { Success = false, Message = "Cannot send messages to a completed call." };

        var message = new CallChatMessage
        {
            CallSessionId = request.CallSessionId,
            SenderId = request.SenderId,
            SenderType = request.SenderType,
            SenderName = request.SenderName,
            Message = request.Message,
            MessageType = request.MessageType,
            AttachmentUrl = request.AttachmentUrl,
            AttachmentName = request.AttachmentName,
            IsRead = false,
            SentAt = DateTime.UtcNow
        };

        await _repository.AddChatMessageAsync(message);
        await _repository.AddEventAsync(new VideoCallEvent
        {
            CallSessionId = request.CallSessionId,
            EventType = CallEventType.ChatMessageSent,
            EventData = System.Text.Json.JsonSerializer.Serialize(new
            {
                message.Id,
                request.SenderId,
                request.SenderType,
                request.MessageType
            })
        });
        await _repository.SaveChangesAsync();

        await _hubContext.Clients.Group(request.CallSessionId).SendAsync("ChatMessageReceived", new
        {
            id = message.Id,
            callSessionId = message.CallSessionId,
            senderId = message.SenderId,
            senderType = message.SenderType,
            senderName = message.SenderName,
            message = message.Message,
            messageType = message.MessageType,
            attachmentUrl = message.AttachmentUrl,
            attachmentName = message.AttachmentName,
            sentAt = message.SentAt
        });

        _logger.LogInformation("Chat message sent: {MessageId} by {SenderId} in session {SessionId}",
            message.Id, request.SenderId, request.CallSessionId);

        return new ApiResponse<ChatMessageResponse>
        {
            Success = true,
            Data = MapToResponse(message),
            Message = "Message sent."
        };
    }

    public async Task<ApiResponse<List<ChatMessageResponse>>> GetMessagesAsync(string callSessionId, int page, int pageSize)
    {
        var messages = await _repository.GetSessionChatMessagesAsync(callSessionId, page, pageSize);
        return new ApiResponse<List<ChatMessageResponse>>
        {
            Success = true,
            Data = messages.Select(MapToResponse).ToList()
        };
    }

    public async Task<ApiResponse<object>> MarkReadAsync(string callSessionId, string participantId)
    {
        await _repository.MarkMessagesReadAsync(callSessionId, participantId);
        return new ApiResponse<object> { Success = true, Message = "Messages marked as read." };
    }

    private static ChatMessageResponse MapToResponse(CallChatMessage m) => new()
    {
        Id = m.Id,
        CallSessionId = m.CallSessionId,
        SenderId = m.SenderId,
        SenderType = m.SenderType,
        SenderName = m.SenderName,
        Message = m.Message,
        MessageType = m.MessageType,
        AttachmentUrl = m.AttachmentUrl,
        AttachmentName = m.AttachmentName,
        IsRead = m.IsRead,
        SentAt = m.SentAt
    };
}
