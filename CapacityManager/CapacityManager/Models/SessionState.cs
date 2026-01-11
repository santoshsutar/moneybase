

namespace CapacityManager.Models;

public class SessionState
{
    
    public Guid SessionId { get; set; } = Guid.NewGuid();
    public SessionStatus Status { get; set; } = SessionStatus.Queued;
    
    public QueueType? QueueType { get; set; }

  
    public int PollMissedCount { get; set; } = 0;

   
    public Guid? AssignedAgentId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    
    public DateTimeOffset LastHeartbeat { get; set; } = DateTimeOffset.UtcNow;
}
public enum SessionStatus
{
    Queued,
    Assigned,
    Active,
    Inactive
}
public enum QueueType
{
    ChatSession,
    Overflow
}