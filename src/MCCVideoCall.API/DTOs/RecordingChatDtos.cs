using System.ComponentModel.DataAnnotations;

namespace MCCVideoCall.API.DTOs;

public class StartRecordingRequest
{
    [Required]
    public string CallSessionId { get; set; } = string.Empty;

    [Required]
    public string RecordedBy { get; set; } = string.Empty;

    [Required]
    public string RecordedByType { get; set; } = string.Empty;

    [Required]
    public string RecordingType { get; set; } = string.Empty;
}

public class StopRecordingRequest
{
    [Required]
    public long RecordingId { get; set; }
}

public class UploadRecordingRequest
{
    [Required]
    public long RecordingId { get; set; }
    public long FileSizeBytes { get; set; }
    public string? FileFormat { get; set; }
    public int DurationSeconds { get; set; }
}

public class RecordingResponse
{
    public long Id { get; set; }
    public string CallSessionId { get; set; } = string.Empty;
    public string RecordingType { get; set; } = string.Empty;
    public string RecordedBy { get; set; } = string.Empty;
    public string RecordedByType { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public long FileSizeBytes { get; set; }
    public string? FileFormat { get; set; }
    public int DurationSeconds { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? StoppedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class SendChatMessageRequest
{
    [Required]
    public string CallSessionId { get; set; } = string.Empty;

    [Required]
    public string SenderId { get; set; } = string.Empty;

    [Required]
    public string SenderType { get; set; } = string.Empty;

    public string? SenderName { get; set; }

    [Required]
    [MaxLength(4000)]
    public string Message { get; set; } = string.Empty;

    public string MessageType { get; set; } = "Text";
    public string? AttachmentUrl { get; set; }
    public string? AttachmentName { get; set; }
}

public class ChatMessageResponse
{
    public long Id { get; set; }
    public string CallSessionId { get; set; } = string.Empty;
    public string SenderId { get; set; } = string.Empty;
    public string SenderType { get; set; } = string.Empty;
    public string? SenderName { get; set; }
    public string Message { get; set; } = string.Empty;
    public string MessageType { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public string? AttachmentName { get; set; }
    public bool IsRead { get; set; }
    public DateTime SentAt { get; set; }
}
