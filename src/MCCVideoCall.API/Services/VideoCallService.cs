using MCCVideoCall.API.DTOs;
using MCCVideoCall.API.Models;
using MCCVideoCall.API.Providers;
using MCCVideoCall.API.Repositories;

namespace MCCVideoCall.API.Services;

public interface IVideoCallService
{
    Task<CreateVideoCallResponse> CreateVideoCallAsync(CreateVideoCallRequest request);
    Task<JoinVideoCallResponse> JoinVideoCallAsync(JoinVideoCallRequest request);
    Task<EndVideoCallResponse> EndVideoCallAsync(EndVideoCallRequest request);
    Task<ApiResponse<object>> CancelVideoCallAsync(CancelVideoCallRequest request);
    Task<ApiResponse<object>> RejectVideoCallAsync(RejectVideoCallRequest request);
    Task<ApiResponse<object>> HeartbeatAsync(HeartbeatRequest request);
    Task<VideoCallSessionDto?> GetCallSessionAsync(string callSessionId);
    Task<List<VideoCallSessionDto>> GetSessionsByPatientAsync(string patientId, int page, int pageSize);
    Task<List<VideoCallSessionDto>> GetSessionsByDoctorAsync(string doctorId, int page, int pageSize);
    Task<ApiResponse<List<VideoCallSessionDto>>> GetHistoryAsync(VideoCallHistoryFilter filter);
    Task ProcessExpiredSessionsAsync();
}

public class VideoCallService : IVideoCallService
{
    private readonly IVideoCallRepository _repository;
    private readonly IVideoCallTokenService _tokenService;
    private readonly IVideoCallProvider _videoProvider;
    private readonly IVideoCallNotificationService _notificationService;
    private readonly IExternalSystemValidator _externalValidator;
    private readonly ILogger<VideoCallService> _logger;

    public VideoCallService(
        IVideoCallRepository repository,
        IVideoCallTokenService tokenService,
        IVideoCallProvider videoProvider,
        IVideoCallNotificationService notificationService,
        IExternalSystemValidator externalValidator,
        ILogger<VideoCallService> logger)
    {
        _repository = repository;
        _tokenService = tokenService;
        _videoProvider = videoProvider;
        _notificationService = notificationService;
        _externalValidator = externalValidator;
        _logger = logger;
    }

    public async Task<CreateVideoCallResponse> CreateVideoCallAsync(CreateVideoCallRequest request)
    {
        _logger.LogInformation("Creating video call: Patient={PatientId}, Doctor={DoctorId}, Source={SourceApp}",
            request.PatientId, request.DoctorId, request.SourceApp);

        var (isValid, validationMessage) = await _externalValidator.ValidateDoctorPatientRelationshipAsync(
            request.DoctorId, request.PatientId);

        if (!isValid)
        {
            _logger.LogWarning("Validation failed for Doctor={DoctorId}, Patient={PatientId}: {Message}",
                request.DoctorId, request.PatientId, validationMessage);
            return new CreateVideoCallResponse { Success = false, Message = validationMessage };
        }

        var existingActive = await _repository.GetActiveSessionAsync(request.PatientId, request.DoctorId);
        if (existingActive != null)
        {
            _logger.LogWarning("Active session already exists: {CallSessionId}", existingActive.CallSessionId);
            return new CreateVideoCallResponse
            {
                Success = false,
                Message = "An active video call session already exists between this doctor and patient.",
                CallSessionId = existingActive.CallSessionId,
                Status = existingActive.Status
            };
        }

        var callSessionId = GenerateCallSessionId();
        var roomId = $"room_{Guid.NewGuid():N}";

        var createRoomResult = await _videoProvider.CreateRoomAsync(new CreateRoomRequest
        {
            RoomId = roomId,
            CreatedBy = request.SourceApp
        });

        if (!createRoomResult.Success)
        {
            _logger.LogError("Failed to create video room for {RoomId}: {Error}", roomId, createRoomResult.ErrorMessage);
            return new CreateVideoCallResponse
            {
                Success = false,
                Message = $"Failed to create video room: {createRoomResult.ErrorMessage}"
            };
        }

        var session = new VideoCallSession
        {
            CallSessionId = callSessionId,
            RoomId = roomId,
            PatientId = request.PatientId,
            DoctorId = request.DoctorId,
            HospitalId = request.HospitalId,
            AppointmentId = request.AppointmentId,
            SourceApp = request.SourceApp,
            Reason = request.Reason,
            Status = CallStatus.Created,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        };

        var (doctorToken, doctorExpiry) = _tokenService.GenerateJoinToken(callSessionId, request.DoctorId, ParticipantType.Doctor);
        var (patientToken, patientExpiry) = _tokenService.GenerateJoinToken(callSessionId, request.PatientId, ParticipantType.Patient);

        var doctorParticipant = new VideoCallParticipant
        {
            CallSessionId = callSessionId,
            ParticipantId = request.DoctorId,
            ParticipantType = ParticipantType.Doctor,
            DisplayName = await _externalValidator.GetDoctorDisplayNameAsync(request.DoctorId),
            JoinToken = doctorToken
        };

        var patientParticipant = new VideoCallParticipant
        {
            CallSessionId = callSessionId,
            ParticipantId = request.PatientId,
            ParticipantType = ParticipantType.Patient,
            DisplayName = await _externalValidator.GetPatientDisplayNameAsync(request.PatientId),
            JoinToken = patientToken
        };

        await _repository.CreateSessionAsync(session);
        await _repository.AddParticipantAsync(doctorParticipant);
        await _repository.AddParticipantAsync(patientParticipant);

        await _repository.AddEventAsync(new VideoCallEvent
        {
            CallSessionId = callSessionId,
            EventType = CallEventType.CallCreated,
            EventData = System.Text.Json.JsonSerializer.Serialize(new
            {
                request.PatientId,
                request.DoctorId,
                request.SourceApp,
                request.Reason
            })
        });

        await _repository.SaveChangesAsync();

        await _notificationService.NotifyCallCreatedAsync(callSessionId, request.PatientId, request.DoctorId);

        _logger.LogInformation("Video call created: {CallSessionId}, Room: {RoomId}", callSessionId, roomId);

        var baseUrl = Environment.GetEnvironmentVariable("VIDEO_CALL_BASE_URL") ?? "https://video.domain.com";
        return new CreateVideoCallResponse
        {
            Success = true,
            CallSessionId = callSessionId,
            RoomId = roomId,
            DoctorJoinToken = doctorToken,
            PatientJoinToken = patientToken,
            DoctorJoinUrl = $"{baseUrl}/join?token={doctorToken}",
            PatientJoinUrl = $"{baseUrl}/join?token={patientToken}",
            Status = CallStatus.Created,
            ExpiresAt = session.ExpiresAt
        };
    }

    public async Task<JoinVideoCallResponse> JoinVideoCallAsync(JoinVideoCallRequest request)
    {
        _logger.LogInformation("Join attempt with token");

        var tokenPayload = _tokenService.ValidateToken(request.Token);
        if (tokenPayload == null)
        {
            _logger.LogWarning("Invalid or expired token");
            return new JoinVideoCallResponse { Success = false, Message = "Invalid or expired join token." };
        }

        var participant = await _repository.GetParticipantByTokenAsync(request.Token);
        if (participant == null || participant.Session == null)
        {
            _logger.LogWarning("Participant not found for token");
            return new JoinVideoCallResponse { Success = false, Message = "Participant not found." };
        }

        var session = participant.Session;
        var terminalStatuses = new[] { CallStatus.Completed, CallStatus.Cancelled, CallStatus.Rejected, CallStatus.Expired, CallStatus.Failed };
        if (terminalStatuses.Contains(session.Status))
        {
            return new JoinVideoCallResponse
            {
                Success = false,
                Message = $"Cannot join. Call is already {session.Status}.",
                Status = session.Status
            };
        }

        participant.IsOnline = true;
        participant.JoinedAt ??= DateTime.UtcNow;
        participant.LastHeartbeat = DateTime.UtcNow;
        await _repository.UpdateParticipantAsync(participant);

        var eventType = participant.ParticipantType == ParticipantType.Doctor
            ? CallEventType.DoctorJoined : CallEventType.PatientJoined;
        await _repository.AddEventAsync(new VideoCallEvent
        {
            CallSessionId = session.CallSessionId,
            EventType = eventType,
            EventData = System.Text.Json.JsonSerializer.Serialize(new { participant.ParticipantId, participant.ParticipantType })
        });

        var allParticipants = await _repository.GetSessionParticipantsAsync(session.CallSessionId);
        var onlineCount = allParticipants.Count(p => p.IsOnline);

        if (onlineCount == 1)
        {
            session.Status = participant.ParticipantType == ParticipantType.Doctor
                ? CallStatus.WaitingForPatient : CallStatus.WaitingForDoctor;
        }
        else if (onlineCount >= 2)
        {
            session.Status = CallStatus.InProgress;
            session.StartedAt ??= DateTime.UtcNow;
            await _repository.AddEventAsync(new VideoCallEvent
            {
                CallSessionId = session.CallSessionId,
                EventType = CallEventType.CallStarted
            });
        }

        await _repository.UpdateSessionAsync(session);
        await _repository.SaveChangesAsync();

        var videoProviderToken = await _videoProvider.GenerateParticipantTokenAsync(
            session.RoomId, participant.ParticipantId, participant.ParticipantType);

        await _notificationService.NotifyParticipantJoinedAsync(session.CallSessionId, participant.ParticipantId, participant.ParticipantType);
        if (onlineCount >= 2)
        {
            await _notificationService.NotifyCallStartedAsync(session.CallSessionId);
        }

        _logger.LogInformation("Participant joined: {ParticipantId} ({Type}) -> {SessionId}",
            participant.ParticipantId, participant.ParticipantType, session.CallSessionId);

        return new JoinVideoCallResponse
        {
            Success = true,
            CallSessionId = session.CallSessionId,
            RoomId = session.RoomId,
            ParticipantType = participant.ParticipantType,
            ParticipantId = participant.ParticipantId,
            DisplayName = participant.DisplayName,
            VideoProviderToken = videoProviderToken,
            Status = session.Status
        };
    }

    public async Task<EndVideoCallResponse> EndVideoCallAsync(EndVideoCallRequest request)
    {
        _logger.LogInformation("Ending call: {CallSessionId}, EndedBy: {EndedBy}", request.CallSessionId, request.EndedBy);

        var session = await _repository.GetByCallSessionIdAsync(request.CallSessionId);
        if (session == null)
        {
            return new EndVideoCallResponse { Success = false, Message = "Call session not found." };
        }

        var now = DateTime.UtcNow;
        session.EndedAt = now;
        session.EndedBy = request.EndedBy;
        session.EndReason = request.EndReason;
        session.Status = CallStatus.Completed;

        if (session.StartedAt.HasValue)
        {
            session.DurationInSeconds = (int)(now - session.StartedAt.Value).TotalSeconds;
        }

        await _repository.UpdateSessionAsync(session);

        foreach (var participant in session.Participants)
        {
            participant.IsOnline = false;
            participant.LeftAt ??= now;
            await _repository.UpdateParticipantAsync(participant);
        }

        await _repository.AddEventAsync(new VideoCallEvent
        {
            CallSessionId = session.CallSessionId,
            EventType = CallEventType.CallEnded,
            EventData = System.Text.Json.JsonSerializer.Serialize(new
            {
                request.EndedBy,
                request.EndReason,
                DurationInSeconds = session.DurationInSeconds
            })
        });

        await _repository.SaveChangesAsync();

        await _videoProvider.EndRoomAsync(session.RoomId);
        await _notificationService.NotifyCallEndedAsync(session.CallSessionId, request.EndReason ?? "Completed");

        _logger.LogInformation("Call ended: {CallSessionId}, Duration: {Duration}s", session.CallSessionId, session.DurationInSeconds);

        return new EndVideoCallResponse
        {
            Success = true,
            Status = CallStatus.Completed,
            StartedAt = session.StartedAt,
            EndedAt = session.EndedAt,
            DurationInMinutes = session.DurationInSeconds / 60
        };
    }

    public async Task<ApiResponse<object>> CancelVideoCallAsync(CancelVideoCallRequest request)
    {
        var session = await _repository.GetByCallSessionIdAsync(request.CallSessionId);
        if (session == null)
            return new ApiResponse<object> { Success = false, Message = "Call session not found." };

        if (session.Status == CallStatus.InProgress || session.Status == CallStatus.Completed)
            return new ApiResponse<object> { Success = false, Message = $"Cannot cancel a call that is {session.Status}." };

        session.Status = CallStatus.Cancelled;
        session.EndedAt = DateTime.UtcNow;
        session.EndedBy = request.CancelledBy;
        session.EndReason = request.Reason;

        await _repository.UpdateSessionAsync(session);
        await _repository.AddEventAsync(new VideoCallEvent
        {
            CallSessionId = session.CallSessionId,
            EventType = CallEventType.CallCancelled,
            EventData = System.Text.Json.JsonSerializer.Serialize(new { request.CancelledBy, request.Reason })
        });
        await _repository.SaveChangesAsync();

        await _notificationService.NotifyCallEndedAsync(session.CallSessionId, "Cancelled by " + request.CancelledBy);

        return new ApiResponse<object> { Success = true, Message = "Call cancelled successfully." };
    }

    public async Task<ApiResponse<object>> RejectVideoCallAsync(RejectVideoCallRequest request)
    {
        var session = await _repository.GetByCallSessionIdAsync(request.CallSessionId);
        if (session == null)
            return new ApiResponse<object> { Success = false, Message = "Call session not found." };

        if (session.Status == CallStatus.InProgress || session.Status == CallStatus.Completed)
            return new ApiResponse<object> { Success = false, Message = $"Cannot reject a call that is {session.Status}." };

        session.Status = CallStatus.Rejected;
        session.EndedAt = DateTime.UtcNow;
        session.EndedBy = request.RejectedBy;
        session.EndReason = request.Reason;

        await _repository.UpdateSessionAsync(session);
        await _repository.AddEventAsync(new VideoCallEvent
        {
            CallSessionId = session.CallSessionId,
            EventType = CallEventType.CallRejected,
            EventData = System.Text.Json.JsonSerializer.Serialize(new { request.RejectedBy, request.Reason })
        });
        await _repository.SaveChangesAsync();

        await _notificationService.NotifyCallEndedAsync(session.CallSessionId, "Rejected by " + request.RejectedBy);

        return new ApiResponse<object> { Success = true, Message = "Call rejected." };
    }

    public async Task<ApiResponse<object>> HeartbeatAsync(HeartbeatRequest request)
    {
        var session = await _repository.GetByCallSessionIdAsync(request.CallSessionId);
        if (session == null)
            return new ApiResponse<object> { Success = false, Message = "Call session not found." };

        var participant = session.Participants
            .FirstOrDefault(p => p.ParticipantId == request.ParticipantId && p.ParticipantType == request.ParticipantType);

        if (participant == null)
            return new ApiResponse<object> { Success = false, Message = "Participant not found." };

        participant.LastHeartbeat = DateTime.UtcNow;
        participant.IsOnline = true;
        await _repository.UpdateParticipantAsync(participant);
        await _repository.SaveChangesAsync();

        return new ApiResponse<object> { Success = true, Message = "Heartbeat received." };
    }

    public async Task<VideoCallSessionDto?> GetCallSessionAsync(string callSessionId)
    {
        var session = await _repository.GetByCallSessionIdAsync(callSessionId);
        return session == null ? null : MapToDto(session);
    }

    public async Task<List<VideoCallSessionDto>> GetSessionsByPatientAsync(string patientId, int page, int pageSize)
    {
        var sessions = await _repository.GetSessionsByPatientAsync(patientId, page, pageSize);
        return sessions.Select(MapToDto).ToList();
    }

    public async Task<List<VideoCallSessionDto>> GetSessionsByDoctorAsync(string doctorId, int page, int pageSize)
    {
        var sessions = await _repository.GetSessionsByDoctorAsync(doctorId, page, pageSize);
        return sessions.Select(MapToDto).ToList();
    }

    public async Task<ApiResponse<List<VideoCallSessionDto>>> GetHistoryAsync(VideoCallHistoryFilter filter)
    {
        var (items, totalCount) = await _repository.GetHistoryAsync(
            filter.PatientId, filter.DoctorId, filter.From, filter.To, filter.Status, filter.Page, filter.PageSize);

        return new ApiResponse<List<VideoCallSessionDto>>
        {
            Success = true,
            Data = items.Select(MapToDto).ToList(),
            Message = $"Found {totalCount} records."
        };
    }

    public async Task ProcessExpiredSessionsAsync()
    {
        var expiredSessions = await _repository.GetExpiredSessionsAsync();
        foreach (var session in expiredSessions)
        {
            session.Status = CallStatus.Expired;
            await _repository.UpdateSessionAsync(session);
            await _repository.AddEventAsync(new VideoCallEvent
            {
                CallSessionId = session.CallSessionId,
                EventType = CallEventType.CallExpired
            });
            _logger.LogInformation("Session expired: {CallSessionId}", session.CallSessionId);
        }
        if (expiredSessions.Count > 0)
            await _repository.SaveChangesAsync();
    }

    private static string GenerateCallSessionId()
    {
        return $"VC-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(10000, 99999)}";
    }

    private static VideoCallSessionDto MapToDto(VideoCallSession session)
    {
        return new VideoCallSessionDto
        {
            CallSessionId = session.CallSessionId,
            RoomId = session.RoomId,
            PatientId = session.PatientId,
            DoctorId = session.DoctorId,
            HospitalId = session.HospitalId,
            AppointmentId = session.AppointmentId,
            SourceApp = session.SourceApp,
            Reason = session.Reason,
            Status = session.Status,
            CreatedAt = session.CreatedAt,
            StartedAt = session.StartedAt,
            EndedAt = session.EndedAt,
            ExpiresAt = session.ExpiresAt,
            EndedBy = session.EndedBy,
            EndReason = session.EndReason,
            DurationInSeconds = session.DurationInSeconds,
            Participants = session.Participants.Select(p => new VideoCallParticipantDto
            {
                ParticipantId = p.ParticipantId,
                ParticipantType = p.ParticipantType,
                DisplayName = p.DisplayName,
                JoinedAt = p.JoinedAt,
                LeftAt = p.LeftAt,
                IsOnline = p.IsOnline
            }).ToList()
        };
    }
}
