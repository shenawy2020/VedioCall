using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MCCVideoCall.API.Models;

public class CallRecording
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string CallSessionId { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string RecordingType { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string RecordedBy { get; set; } = string.Empty;

    [MaxLength(50)]
    public string RecordedByType { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? FilePath { get; set; }

    public long FileSizeBytes { get; set; }

    [MaxLength(20)]
    public string? FileFormat { get; set; }

    public int DurationSeconds { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StoppedAt { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = RecordingStatus.Recording;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(CallSessionId))]
    public VideoCallSession? Session { get; set; }
}

public static class RecordingStatus
{
    public const string Recording = "Recording";
    public const string Completed = "Completed";
    public const string Failed = "Failed";
    public const string Uploading = "Uploading";
    public const string Ready = "Ready";
}

public static class RecordingType
{
    public const string Audio = "Audio";
    public const string Video = "Video";
    public const string Screen = "Screen";
}

public class CallChatMessage
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string CallSessionId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string SenderId { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string SenderType { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? SenderName { get; set; }

    [Required]
    [MaxLength(4000)]
    public string Message { get; set; } = string.Empty;

    [MaxLength(20)]
    public string MessageType { get; set; } = ChatMessageType.Text;

    [MaxLength(500)]
    public string? AttachmentUrl { get; set; }

    [MaxLength(200)]
    public string? AttachmentName { get; set; }

    public bool IsRead { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(CallSessionId))]
    public VideoCallSession? Session { get; set; }
}

public static class ChatMessageType
{
    public const string Text = "Text";
    public const string Image = "Image";
    public const string File = "File";
    public const string System = "System";
}

public static class CallEventType
{
    public const string CallCreated = "CallCreated";
    public const string TokenGenerated = "TokenGenerated";
    public const string DoctorNotified = "DoctorNotified";
    public const string PatientNotified = "PatientNotified";
    public const string DoctorJoined = "DoctorJoined";
    public const string PatientJoined = "PatientJoined";
    public const string CallStarted = "CallStarted";
    public const string DoctorLeft = "DoctorLeft";
    public const string PatientLeft = "PatientLeft";
    public const string CallEnded = "CallEnded";
    public const string CallCancelled = "CallCancelled";
    public const string CallRejected = "CallRejected";
    public const string CallExpired = "CallExpired";
    public const string ProviderError = "ProviderError";
    public const string ConnectionError = "ConnectionError";
    public const string HeartbeatReceived = "HeartbeatReceived";
    public const string RecordingStarted = "RecordingStarted";
    public const string RecordingStopped = "RecordingStopped";
    public const string RecordingUploaded = "RecordingUploaded";
    public const string ChatMessageSent = "ChatMessageSent";
}
