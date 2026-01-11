
namespace CapacityManager.Models;

public record CreateChatResponse(
    Guid sessionId,
    string status
);

public record PollResponse(
    SessionStatus status,
    Guid? assignedAgentId,
    int pollMissedCount,
    DateTimeOffset lastHeartbeat
);

public record ErrorResponse(
    string error
);