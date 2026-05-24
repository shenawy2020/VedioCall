using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MCCVideoCall.API.Models;

public class VideoCallParticipant
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string CallSessionId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ParticipantId { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string ParticipantType { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? DisplayName { get; set; }

    [Required]
    public string JoinToken { get; set; } = string.Empty;

    public DateTime? JoinedAt { get; set; }
    public DateTime? LeftAt { get; set; }
    public DateTime? LastHeartbeat { get; set; }

    public bool IsOnline { get; set; }

    [ForeignKey(nameof(CallSessionId))]
    public VideoCallSession? Session { get; set; }
}

public class VideoCallEvent
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string CallSessionId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string EventType { get; set; } = string.Empty;

    public string? EventData { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(CallSessionId))]
    public VideoCallSession? Session { get; set; }
}
