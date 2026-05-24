namespace MCCVideoCall.API.Providers;

public class CreateRoomResult
{
    public bool Success { get; set; }
    public string? RoomId { get; set; }
    public string? ErrorMessage { get; set; }
}

public class CreateRoomRequest
{
    public string RoomId { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
}

public interface IVideoCallProvider
{
    Task<CreateRoomResult> CreateRoomAsync(CreateRoomRequest request);
    Task<string> GenerateParticipantTokenAsync(string roomId, string participantId, string role);
    Task<bool> EndRoomAsync(string roomId);
    Task<bool> IsRoomActiveAsync(string roomId);
}
