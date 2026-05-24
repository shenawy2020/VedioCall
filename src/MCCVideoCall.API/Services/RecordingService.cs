using MCCVideoCall.API.DTOs;
using MCCVideoCall.API.Hubs;
using MCCVideoCall.API.Models;
using MCCVideoCall.API.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace MCCVideoCall.API.Services;

public interface IRecordingService
{
    Task<ApiResponse<RecordingResponse>> StartRecordingAsync(StartRecordingRequest request);
    Task<ApiResponse<RecordingResponse>> StopRecordingAsync(StopRecordingRequest request);
    Task<ApiResponse<RecordingResponse>> UploadRecordingChunkAsync(long recordingId, byte[] chunk, int index, int totalChunks);
    Task<ApiResponse<List<RecordingResponse>>> GetSessionRecordingsAsync(string callSessionId);
}

public class RecordingService : IRecordingService
{
    private readonly IVideoCallRepository _repository;
    private readonly IHubContext<VideoCallHub> _hubContext;
    private readonly ILogger<RecordingService> _logger;
    private readonly string _storagePath;

    public RecordingService(
        IVideoCallRepository repository,
        IHubContext<VideoCallHub> hubContext,
        IConfiguration configuration,
        ILogger<RecordingService> logger)
    {
        _repository = repository;
        _hubContext = hubContext;
        _logger = logger;
        _storagePath = configuration.GetValue<string>("VideoCall:RecordingStoragePath") ?? "Recordings";
        Directory.CreateDirectory(_storagePath);
    }

    public async Task<ApiResponse<RecordingResponse>> StartRecordingAsync(StartRecordingRequest request)
    {
        var session = await _repository.GetByCallSessionIdAsync(request.CallSessionId);
        if (session == null)
            return new ApiResponse<RecordingResponse> { Success = false, Message = "Session not found." };

        if (session.Status != CallStatus.InProgress)
            return new ApiResponse<RecordingResponse> { Success = false, Message = "Recording can only be started during an active call." };

        var validTypes = new[] { RecordingType.Audio, RecordingType.Video, RecordingType.Screen };
        if (!validTypes.Contains(request.RecordingType))
            return new ApiResponse<RecordingResponse> { Success = false, Message = "Invalid recording type." };

        var recording = new CallRecording
        {
            CallSessionId = request.CallSessionId,
            RecordingType = request.RecordingType,
            RecordedBy = request.RecordedBy,
            RecordedByType = request.RecordedByType,
            Status = RecordingStatus.Recording,
            StartedAt = DateTime.UtcNow
        };

        await _repository.StartRecordingAsync(recording);
        await _repository.AddEventAsync(new VideoCallEvent
        {
            CallSessionId = request.CallSessionId,
            EventType = CallEventType.RecordingStarted,
            EventData = System.Text.Json.JsonSerializer.Serialize(new
            {
                request.RecordingType,
                request.RecordedBy
            })
        });
        await _repository.SaveChangesAsync();

        await _hubContext.Clients.Group(request.CallSessionId).SendAsync("RecordingStarted", new
        {
            recordingId = recording.Id,
            recordingType = request.RecordingType,
            recordedBy = request.RecordedBy,
            timestamp = DateTime.UtcNow
        });

        _logger.LogInformation("Recording started: {RecordingId} for session {CallSessionId}, type {Type}",
            recording.Id, request.CallSessionId, request.RecordingType);

        return new ApiResponse<RecordingResponse>
        {
            Success = true,
            Data = MapToResponse(recording),
            Message = "Recording started."
        };
    }

    public async Task<ApiResponse<RecordingResponse>> StopRecordingAsync(StopRecordingRequest request)
    {
        var recording = await _repository.GetRecordingAsync(request.RecordingId);
        if (recording == null)
            return new ApiResponse<RecordingResponse> { Success = false, Message = "Recording not found." };

        if (recording.Status == RecordingStatus.Ready)
            return new ApiResponse<RecordingResponse> { Success = false, Message = "Recording already stopped." };

        recording.StoppedAt = DateTime.UtcNow;
        recording.DurationSeconds = (int)(recording.StoppedAt.Value - recording.StartedAt).TotalSeconds;
        recording.Status = RecordingStatus.Completed;

        await _repository.UpdateRecordingAsync(recording);
        await _repository.AddEventAsync(new VideoCallEvent
        {
            CallSessionId = recording.CallSessionId,
            EventType = CallEventType.RecordingStopped,
            EventData = System.Text.Json.JsonSerializer.Serialize(new
            {
                recording.Id,
                recording.DurationSeconds
            })
        });
        await _repository.SaveChangesAsync();

        await _hubContext.Clients.Group(recording.CallSessionId).SendAsync("RecordingStopped", new
        {
            recordingId = recording.Id,
            durationSeconds = recording.DurationSeconds,
            timestamp = DateTime.UtcNow
        });

        _logger.LogInformation("Recording stopped: {RecordingId}, Duration: {Duration}s",
            recording.Id, recording.DurationSeconds);

        return new ApiResponse<RecordingResponse>
        {
            Success = true,
            Data = MapToResponse(recording),
            Message = "Recording stopped."
        };
    }

    public async Task<ApiResponse<RecordingResponse>> UploadRecordingChunkAsync(
        long recordingId, byte[] chunk, int index, int totalChunks)
    {
        var recording = await _repository.GetRecordingAsync(recordingId);
        if (recording == null)
            return new ApiResponse<RecordingResponse> { Success = false, Message = "Recording not found." };

        var filePath = Path.Combine(_storagePath, $"{recording.CallSessionId}_{recording.Id}.webm");
        var mode = index == 0 ? FileMode.Create : FileMode.Append;

        await using var stream = new FileStream(filePath, mode, FileAccess.Write);
        await stream.WriteAsync(chunk);

        if (index == totalChunks - 1)
        {
            recording.Status = RecordingStatus.Ready;
            recording.FilePath = filePath;
            recording.FileSizeBytes = new FileInfo(filePath).Length;
            recording.FileFormat = "webm";

            await _repository.UpdateRecordingAsync(recording);
            await _repository.AddEventAsync(new VideoCallEvent
            {
                CallSessionId = recording.CallSessionId,
                EventType = CallEventType.RecordingUploaded,
                EventData = System.Text.Json.JsonSerializer.Serialize(new
                {
                    recording.Id,
                    recording.FilePath,
                    recording.FileSizeBytes
                })
            });
            await _repository.SaveChangesAsync();
        }

        return new ApiResponse<RecordingResponse>
        {
            Success = true,
            Data = MapToResponse(recording),
            Message = index == totalChunks - 1 ? "Recording uploaded successfully." : "Chunk received."
        };
    }

    public async Task<ApiResponse<List<RecordingResponse>>> GetSessionRecordingsAsync(string callSessionId)
    {
        var recordings = await _repository.GetSessionRecordingsAsync(callSessionId);
        return new ApiResponse<List<RecordingResponse>>
        {
            Success = true,
            Data = recordings.Select(MapToResponse).ToList()
        };
    }

    private static RecordingResponse MapToResponse(CallRecording r) => new()
    {
        Id = r.Id,
        CallSessionId = r.CallSessionId,
        RecordingType = r.RecordingType,
        RecordedBy = r.RecordedBy,
        RecordedByType = r.RecordedByType,
        FilePath = r.FilePath,
        FileSizeBytes = r.FileSizeBytes,
        FileFormat = r.FileFormat,
        DurationSeconds = r.DurationSeconds,
        StartedAt = r.StartedAt,
        StoppedAt = r.StoppedAt,
        Status = r.Status,
        CreatedAt = r.CreatedAt
    };
}
