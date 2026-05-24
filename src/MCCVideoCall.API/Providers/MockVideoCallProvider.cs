namespace MCCVideoCall.API.Providers;

public class MockVideoCallProvider : IVideoCallProvider
{
    private readonly ILogger<MockVideoCallProvider> _logger;
    private static readonly HashSet<string> _activeRooms = new();

    public MockVideoCallProvider(ILogger<MockVideoCallProvider> logger)
    {
        _logger = logger;
    }

    public Task<CreateRoomResult> CreateRoomAsync(CreateRoomRequest request)
    {
        _activeRooms.Add(request.RoomId);
        _logger.LogInformation("[Mock] Room created: {RoomId}", request.RoomId);

        return Task.FromResult(new CreateRoomResult
        {
            Success = true,
            RoomId = request.RoomId
        });
    }

    public Task<string> GenerateParticipantTokenAsync(string roomId, string participantId, string role)
    {
        var token = $"mock_rtc_{roomId}_{participantId}_{role}_{Guid.NewGuid():N}";
        _logger.LogInformation("[Mock] Token generated for {ParticipantId} as {Role} in room {RoomId}", participantId, role, roomId);
        return Task.FromResult(token);
    }

    public Task<bool> EndRoomAsync(string roomId)
    {
        var removed = _activeRooms.Remove(roomId);
        _logger.LogInformation("[Mock] Room ended: {RoomId}, WasActive: {WasActive}", roomId, removed);
        return Task.FromResult(true);
    }

    public Task<bool> IsRoomActiveAsync(string roomId)
    {
        return Task.FromResult(_activeRooms.Contains(roomId));
    }
}
