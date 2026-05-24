using Microsoft.EntityFrameworkCore;
using MCCVideoCall.API.Models;

namespace MCCVideoCall.API.Data;

public class VideoCallDbContext : DbContext
{
    public VideoCallDbContext(DbContextOptions<VideoCallDbContext> options) : base(options) { }

    public DbSet<VideoCallSession> VideoCallSessions => Set<VideoCallSession>();
    public DbSet<VideoCallParticipant> VideoCallParticipants => Set<VideoCallParticipant>();
    public DbSet<VideoCallEvent> VideoCallEvents => Set<VideoCallEvent>();
    public DbSet<CallRecording> CallRecordings => Set<CallRecording>();
    public DbSet<CallChatMessage> CallChatMessages => Set<CallChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VideoCallSession>(entity =>
        {
            entity.HasIndex(e => e.CallSessionId).IsUnique();
            entity.HasIndex(e => e.PatientId);
            entity.HasIndex(e => e.DoctorId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.CreatedAt);

            entity.HasMany(e => e.Participants)
                  .WithOne(p => p.Session)
                  .HasForeignKey(p => p.CallSessionId)
                  .HasPrincipalKey(e => e.CallSessionId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Events)
                  .WithOne(ev => ev.Session)
                  .HasForeignKey(ev => ev.CallSessionId)
                  .HasPrincipalKey(e => e.CallSessionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<VideoCallParticipant>(entity =>
        {
            entity.HasIndex(e => e.CallSessionId);
            entity.HasIndex(e => e.JoinToken).IsUnique();
            entity.HasIndex(e => new { e.CallSessionId, e.ParticipantId }).IsUnique();
        });

        modelBuilder.Entity<VideoCallEvent>(entity =>
        {
            entity.HasIndex(e => e.CallSessionId);
            entity.HasIndex(e => e.EventType);
            entity.HasIndex(e => e.CreatedAt);
        });

        modelBuilder.Entity<CallRecording>(entity =>
        {
            entity.HasIndex(e => e.CallSessionId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.CreatedAt);

            entity.HasOne(e => e.Session)
                  .WithMany()
                  .HasForeignKey(e => e.CallSessionId)
                  .HasPrincipalKey(s => s.CallSessionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CallChatMessage>(entity =>
        {
            entity.HasIndex(e => e.CallSessionId);
            entity.HasIndex(e => e.SentAt);

            entity.HasOne(e => e.Session)
                  .WithMany()
                  .HasForeignKey(e => e.CallSessionId)
                  .HasPrincipalKey(s => s.CallSessionId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
