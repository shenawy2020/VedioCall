using Microsoft.EntityFrameworkCore;
using MCCVideoCall.API.Data;
using MCCVideoCall.API.Models;

namespace MCCVideoCall.API.Repositories;

public interface IVideoCallRepository
{
    Task<VideoCallSession?> GetByCallSessionIdAsync(string callSessionId);
    Task<VideoCallSession?> GetActiveSessionAsync(string patientId, string doctorId);
    Task<VideoCallSession> CreateSessionAsync(VideoCallSession session);
    Task UpdateSessionAsync(VideoCallSession session);

    Task<VideoCallParticipant?> GetParticipantByTokenAsync(string token);
    Task AddParticipantAsync(VideoCallParticipant participant);
    Task UpdateParticipantAsync(VideoCallParticipant participant);
    Task<List<VideoCallParticipant>> GetSessionParticipantsAsync(string callSessionId);

    Task AddEventAsync(VideoCallEvent callEvent);
    Task<List<VideoCallEvent>> GetSessionEventsAsync(string callSessionId);

    Task<CallRecording> StartRecordingAsync(CallRecording recording);
    Task<CallRecording?> GetRecordingAsync(long recordingId);
    Task UpdateRecordingAsync(CallRecording recording);
    Task<List<CallRecording>> GetSessionRecordingsAsync(string callSessionId);

    Task<CallChatMessage> AddChatMessageAsync(CallChatMessage message);
    Task<List<CallChatMessage>> GetSessionChatMessagesAsync(string callSessionId, int page = 1, int pageSize = 50);
    Task MarkMessagesReadAsync(string callSessionId, string participantId);

    Task<List<VideoCallSession>> GetSessionsByPatientAsync(string patientId, int page = 1, int pageSize = 20);
    Task<List<VideoCallSession>> GetSessionsByDoctorAsync(string doctorId, int page = 1, int pageSize = 20);
    Task<(List<VideoCallSession> Items, int TotalCount)> GetHistoryAsync(
        string? patientId, string? doctorId, DateTime? from, DateTime? to, string? status, int page, int pageSize);

    Task<List<VideoCallSession>> GetExpiredSessionsAsync();
    Task SaveChangesAsync();
}

public class VideoCallRepository : IVideoCallRepository
{
    private readonly VideoCallDbContext _context;
    private readonly ILogger<VideoCallRepository> _logger;

    public VideoCallRepository(VideoCallDbContext context, ILogger<VideoCallRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<VideoCallSession?> GetByCallSessionIdAsync(string callSessionId)
    {
        return await _context.VideoCallSessions
            .Include(s => s.Participants)
            .Include(s => s.Events)
            .FirstOrDefaultAsync(s => s.CallSessionId == callSessionId);
    }

    public async Task<VideoCallSession?> GetActiveSessionAsync(string patientId, string doctorId)
    {
        var activeStatuses = new[] {
            CallStatus.Created, CallStatus.WaitingForDoctor, CallStatus.WaitingForPatient,
            CallStatus.InProgress, CallStatus.Disconnected
        };

        return await _context.VideoCallSessions
            .FirstOrDefaultAsync(s =>
                s.PatientId == patientId &&
                s.DoctorId == doctorId &&
                activeStatuses.Contains(s.Status));
    }

    public async Task<VideoCallSession> CreateSessionAsync(VideoCallSession session)
    {
        await _context.VideoCallSessions.AddAsync(session);
        return session;
    }

    public async Task UpdateSessionAsync(VideoCallSession session)
    {
        _context.VideoCallSessions.Update(session);
        await Task.CompletedTask;
    }

    public async Task<VideoCallParticipant?> GetParticipantByTokenAsync(string token)
    {
        return await _context.VideoCallParticipants
            .Include(p => p.Session)
            .ThenInclude(s => s!.Participants)
            .FirstOrDefaultAsync(p => p.JoinToken == token);
    }

    public async Task AddParticipantAsync(VideoCallParticipant participant)
    {
        await _context.VideoCallParticipants.AddAsync(participant);
    }

    public async Task UpdateParticipantAsync(VideoCallParticipant participant)
    {
        _context.VideoCallParticipants.Update(participant);
        await Task.CompletedTask;
    }

    public async Task<List<VideoCallParticipant>> GetSessionParticipantsAsync(string callSessionId)
    {
        return await _context.VideoCallParticipants
            .Where(p => p.CallSessionId == callSessionId)
            .ToListAsync();
    }

    public async Task AddEventAsync(VideoCallEvent callEvent)
    {
        await _context.VideoCallEvents.AddAsync(callEvent);
    }

    public async Task<List<VideoCallEvent>> GetSessionEventsAsync(string callSessionId)
    {
        return await _context.VideoCallEvents
            .Where(e => e.CallSessionId == callSessionId)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<VideoCallSession>> GetSessionsByPatientAsync(string patientId, int page = 1, int pageSize = 20)
    {
        return await _context.VideoCallSessions
            .Where(s => s.PatientId == patientId)
            .Include(s => s.Participants)
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<List<VideoCallSession>> GetSessionsByDoctorAsync(string doctorId, int page = 1, int pageSize = 20)
    {
        return await _context.VideoCallSessions
            .Where(s => s.DoctorId == doctorId)
            .Include(s => s.Participants)
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<(List<VideoCallSession> Items, int TotalCount)> GetHistoryAsync(
        string? patientId, string? doctorId, DateTime? from, DateTime? to, string? status, int page, int pageSize)
    {
        var query = _context.VideoCallSessions.AsQueryable();

        if (!string.IsNullOrEmpty(patientId))
            query = query.Where(s => s.PatientId == patientId);
        if (!string.IsNullOrEmpty(doctorId))
            query = query.Where(s => s.DoctorId == doctorId);
        if (from.HasValue)
            query = query.Where(s => s.CreatedAt >= from.Value);
        if (to.HasValue)
            query = query.Where(s => s.CreatedAt <= to.Value);
        if (!string.IsNullOrEmpty(status))
            query = query.Where(s => s.Status == status);

        var totalCount = await query.CountAsync();
        var items = await query
            .Include(s => s.Participants)
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<List<VideoCallSession>> GetExpiredSessionsAsync()
    {
        var activeStatuses = new[] {
            CallStatus.Created, CallStatus.WaitingForDoctor, CallStatus.WaitingForPatient
        };

        return await _context.VideoCallSessions
            .Where(s => activeStatuses.Contains(s.Status) && s.ExpiresAt < DateTime.UtcNow)
            .ToListAsync();
    }

    public async Task<CallRecording> StartRecordingAsync(CallRecording recording)
    {
        await _context.CallRecordings.AddAsync(recording);
        return recording;
    }

    public async Task<CallRecording?> GetRecordingAsync(long recordingId)
    {
        return await _context.CallRecordings.FindAsync(recordingId);
    }

    public async Task UpdateRecordingAsync(CallRecording recording)
    {
        _context.CallRecordings.Update(recording);
        await Task.CompletedTask;
    }

    public async Task<List<CallRecording>> GetSessionRecordingsAsync(string callSessionId)
    {
        return await _context.CallRecordings
            .Where(r => r.CallSessionId == callSessionId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<CallChatMessage> AddChatMessageAsync(CallChatMessage message)
    {
        await _context.CallChatMessages.AddAsync(message);
        return message;
    }

    public async Task<List<CallChatMessage>> GetSessionChatMessagesAsync(string callSessionId, int page = 1, int pageSize = 50)
    {
        return await _context.CallChatMessages
            .Where(m => m.CallSessionId == callSessionId)
            .OrderByDescending(m => m.SentAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .OrderBy(m => m.SentAt)
            .ToListAsync();
    }

    public async Task MarkMessagesReadAsync(string callSessionId, string participantId)
    {
        var unread = await _context.CallChatMessages
            .Where(m => m.CallSessionId == callSessionId && m.SenderId != participantId && !m.IsRead)
            .ToListAsync();

        foreach (var msg in unread)
        {
            msg.IsRead = true;
        }
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
