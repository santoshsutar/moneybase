using System.Collections.Concurrent;

namespace CapacityManager.Models;

public class Queues
{
    public ConcurrentQueue<Guid> ChatSessionQueue { get; set; } = new();

    public ConcurrentQueue<Guid> OverflowQueue { get; set; } = new();
}
