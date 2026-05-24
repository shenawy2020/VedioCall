using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MCCVideoCall.API.DTOs;
using MCCVideoCall.API.Services;

namespace MCCVideoCall.API.Controllers;

[ApiController]
[Route("api/video-calls")]
[Authorize]
public class VideoCallsController : ControllerBase
{
    private readonly IVideoCallService _videoCallService;
    private readonly IRecordingService _recordingService;
    private readonly IChatService _chatService;
    private readonly ILogger<VideoCallsController> _logger;

    public VideoCallsController(
        IVideoCallService videoCallService,
        IRecordingService recordingService,
        IChatService chatService,
        ILogger<VideoCallsController> logger)
    {
        _videoCallService = videoCallService;
        _recordingService = recordingService;
        _chatService = chatService;
        _logger = logger;
    }

    [HttpPost("create")]
    [AllowAnonymous]
    public async Task<IActionResult> Create([FromBody] CreateVideoCallRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<object> { Success = false, Errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList() });

        _logger.LogInformation("API: Create video call from {SourceApp}", request.SourceApp);
        var result = await _videoCallService.CreateVideoCallAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("join")]
    [AllowAnonymous]
    public async Task<IActionResult> Join([FromBody] JoinVideoCallRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<object> { Success = false, Errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList() });

        _logger.LogInformation("API: Join video call");
        var result = await _videoCallService.JoinVideoCallAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("end")]
    public async Task<IActionResult> End([FromBody] EndVideoCallRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<object> { Success = false, Errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList() });

        _logger.LogInformation("API: End video call {CallSessionId}", request.CallSessionId);
        var result = await _videoCallService.EndVideoCallAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("cancel")]
    public async Task<IActionResult> Cancel([FromBody] CancelVideoCallRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<object> { Success = false, Errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList() });

        _logger.LogInformation("API: Cancel video call {CallSessionId}", request.CallSessionId);
        var result = await _videoCallService.CancelVideoCallAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("reject")]
    public async Task<IActionResult> Reject([FromBody] RejectVideoCallRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<object> { Success = false, Errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList() });

        _logger.LogInformation("API: Reject video call {CallSessionId}", request.CallSessionId);
        var result = await _videoCallService.RejectVideoCallAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("heartbeat")]
    [AllowAnonymous]
    public async Task<IActionResult> Heartbeat([FromBody] HeartbeatRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<object> { Success = false, Errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList() });

        var result = await _videoCallService.HeartbeatAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{callSessionId}")]
    public async Task<IActionResult> GetSession(string callSessionId)
    {
        _logger.LogInformation("API: Get session {CallSessionId}", callSessionId);
        var result = await _videoCallService.GetCallSessionAsync(callSessionId);
        return result != null ? Ok(new ApiResponse<VideoCallSessionDto> { Success = true, Data = result }) : NotFound(new ApiResponse<object> { Success = false, Message = "Session not found." });
    }

    [HttpGet("by-patient/{patientId}")]
    public async Task<IActionResult> GetByPatient(string patientId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        _logger.LogInformation("API: Get sessions for patient {PatientId}", patientId);
        var result = await _videoCallService.GetSessionsByPatientAsync(patientId, page, pageSize);
        return Ok(new ApiResponse<List<VideoCallSessionDto>> { Success = true, Data = result });
    }

    [HttpGet("by-doctor/{doctorId}")]
    public async Task<IActionResult> GetByDoctor(string doctorId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        _logger.LogInformation("API: Get sessions for doctor {DoctorId}", doctorId);
        var result = await _videoCallService.GetSessionsByDoctorAsync(doctorId, page, pageSize);
        return Ok(new ApiResponse<List<VideoCallSessionDto>> { Success = true, Data = result });
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(
        [FromQuery] string? patientId,
        [FromQuery] string? doctorId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        _logger.LogInformation("API: Get history");
        var filter = new VideoCallHistoryFilter
        {
            PatientId = patientId,
            DoctorId = doctorId,
            From = from,
            To = to,
            Status = status,
            Page = page,
            PageSize = pageSize
        };
        var result = await _videoCallService.GetHistoryAsync(filter);
        return Ok(result);
    }

    [HttpPost("recording/start")]
    public async Task<IActionResult> StartRecording([FromBody] StartRecordingRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<object> { Success = false, Errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList() });

        var result = await _recordingService.StartRecordingAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("recording/stop")]
    public async Task<IActionResult> StopRecording([FromBody] StopRecordingRequest request)
    {
        var result = await _recordingService.StopRecordingAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("recording/upload")]
    [RequestSizeLimit(50_000_000)]
    public async Task<IActionResult> UploadRecordingChunk(
        [FromForm] long recordingId,
        [FromForm] int chunkIndex,
        [FromForm] int totalChunks,
        IFormFile chunk)
    {
        if (chunk == null || chunk.Length == 0)
            return BadRequest(new ApiResponse<object> { Success = false, Message = "Empty chunk." });

        using var ms = new MemoryStream();
        await chunk.CopyToAsync(ms);
        var result = await _recordingService.UploadRecordingChunkAsync(recordingId, ms.ToArray(), chunkIndex, totalChunks);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{callSessionId}/recordings")]
    public async Task<IActionResult> GetRecordings(string callSessionId)
    {
        var result = await _recordingService.GetSessionRecordingsAsync(callSessionId);
        return Ok(result);
    }

    [HttpGet("{callSessionId}/recordings/{recordingId}/download")]
    public async Task<IActionResult> DownloadRecording(string callSessionId, long recordingId)
    {
        var recordings = await _recordingService.GetSessionRecordingsAsync(callSessionId);
        var recording = recordings.Data?.FirstOrDefault(r => r.Id == recordingId);
        if (recording == null || string.IsNullOrEmpty(recording.FilePath) || !System.IO.File.Exists(recording.FilePath))
            return NotFound(new ApiResponse<object> { Success = false, Message = "Recording file not found." });

        var stream = new FileStream(recording.FilePath, FileMode.Open, FileAccess.Read);
        return File(stream, "video/webm", $"recording_{recordingId}.webm");
    }

    [HttpPost("chat/send")]
    [AllowAnonymous]
    public async Task<IActionResult> SendChatMessage([FromBody] SendChatMessageRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<object> { Success = false, Errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList() });

        var result = await _chatService.SendMessageAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{callSessionId}/chat/messages")]
    public async Task<IActionResult> GetChatMessages(string callSessionId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var result = await _chatService.GetMessagesAsync(callSessionId, page, pageSize);
        return Ok(result);
    }

    [HttpPost("{callSessionId}/chat/read")]
    public async Task<IActionResult> MarkChatRead(string callSessionId, [FromBody] MarkReadRequest request)
    {
        var result = await _chatService.MarkReadAsync(callSessionId, request.ParticipantId);
        return Ok(result);
    }
}

public class MarkReadRequest
{
    public string ParticipantId { get; set; } = string.Empty;
}
