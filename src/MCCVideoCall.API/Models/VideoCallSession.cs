using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MCCVideoCall.API.Models;

public class VideoCallSession
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string CallSessionId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string RoomId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string PatientId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string DoctorId { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? HospitalId { get; set; }

    [MaxLength(100)]
    public string? AppointmentId { get; set; }

    [MaxLength(100)]
    public string? SourceApp { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = CallStatus.Created;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }

    [MaxLength(50)]
    public string? EndedBy { get; set; }

    [MaxLength(500)]
    public string? EndReason { get; set; }
    public int? DurationInSeconds { get; set; }

    public ICollection<VideoCallParticipant> Participants { get; set; } = new List<VideoCallParticipant>();
    public ICollection<VideoCallEvent> Events { get; set; } = new List<VideoCallEvent>();
}

public static class CallStatus
{
    public const string Created = "Created";
    public const string WaitingForDoctor = "WaitingForDoctor";
    public const string WaitingForPatient = "WaitingForPatient";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
    public const string Rejected = "Rejected";
    public const string Expired = "Expired";
    public const string Failed = "Failed";
    public const string Disconnected = "Disconnected";
}

public static class ParticipantType
{
    public const string Doctor = "Doctor";
    public const string Patient = "Patient";
}


