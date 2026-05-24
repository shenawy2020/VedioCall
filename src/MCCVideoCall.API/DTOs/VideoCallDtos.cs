using System.ComponentModel.DataAnnotations;

namespace MCCVideoCall.API.DTOs;

public class CreateVideoCallRequest
{
    [Required(ErrorMessage = "PatientId is required")]
    public string PatientId { get; set; } = string.Empty;

    [Required(ErrorMessage = "DoctorId is required")]
    public string DoctorId { get; set; } = string.Empty;

    public string? HospitalId { get; set; }

    [Required(ErrorMessage = "SourceApp is required")]
    public string SourceApp { get; set; } = string.Empty;

    public string? AppointmentId { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}

public class CreateVideoCallResponse
{
    public bool Success { get; set; }
    public string? CallSessionId { get; set; }
    public string? RoomId { get; set; }
    public string? DoctorJoinToken { get; set; }
    public string? PatientJoinToken { get; set; }
    public string? DoctorJoinUrl { get; set; }
    public string? PatientJoinUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? ExpiresAt { get; set; }
    public string? Message { get; set; }
}

public class JoinVideoCallRequest
{
    [Required(ErrorMessage = "Token is required")]
    public string Token { get; set; } = string.Empty;
}

public class JoinVideoCallResponse
{
    public bool Success { get; set; }
    public string? CallSessionId { get; set; }
    public string? RoomId { get; set; }
    public string? ParticipantType { get; set; }
    public string? ParticipantId { get; set; }
    public string? DisplayName { get; set; }
    public string? VideoProviderToken { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Message { get; set; }
}

public class EndVideoCallRequest
{
    [Required(ErrorMessage = "CallSessionId is required")]
    public string CallSessionId { get; set; } = string.Empty;

    [Required(ErrorMessage = "EndedBy is required")]
    public string EndedBy { get; set; } = string.Empty;

    public string? EndReason { get; set; }
}

public class EndVideoCallResponse
{
    public bool Success { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int? DurationInMinutes { get; set; }
    public string? Message { get; set; }
}

public class CancelVideoCallRequest
{
    [Required(ErrorMessage = "CallSessionId is required")]
    public string CallSessionId { get; set; } = string.Empty;

    [Required(ErrorMessage = "CancelledBy is required")]
    public string CancelledBy { get; set; } = string.Empty;

    public string? Reason { get; set; }
}

public class RejectVideoCallRequest
{
    [Required(ErrorMessage = "CallSessionId is required")]
    public string CallSessionId { get; set; } = string.Empty;

    [Required(ErrorMessage = "RejectedBy is required")]
    public string RejectedBy { get; set; } = string.Empty;

    public string? Reason { get; set; }
}

public class HeartbeatRequest
{
    [Required(ErrorMessage = "CallSessionId is required")]
    public string CallSessionId { get; set; } = string.Empty;

    [Required(ErrorMessage = "ParticipantId is required")]
    public string ParticipantId { get; set; } = string.Empty;

    [Required(ErrorMessage = "ParticipantType is required")]
    public string ParticipantType { get; set; } = string.Empty;
}

public class VideoCallHistoryFilter
{
    public string? PatientId { get; set; }
    public string? DoctorId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class VideoCallSessionDto
{
    public string CallSessionId { get; set; } = string.Empty;
    public string RoomId { get; set; } = string.Empty;
    public string PatientId { get; set; } = string.Empty;
    public string DoctorId { get; set; } = string.Empty;
    public string? HospitalId { get; set; }
    public string? AppointmentId { get; set; }
    public string? SourceApp { get; set; }
    public string? Reason { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? EndedBy { get; set; }
    public string? EndReason { get; set; }
    public int? DurationInSeconds { get; set; }
    public List<VideoCallParticipantDto> Participants { get; set; } = new();
}

public class VideoCallParticipantDto
{
    public string ParticipantId { get; set; } = string.Empty;
    public string ParticipantType { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public DateTime? JoinedAt { get; set; }
    public DateTime? LeftAt { get; set; }
    public bool IsOnline { get; set; }
}

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public List<string>? Errors { get; set; }
}
