using System.Collections.Generic;

namespace CapacityManager.Models;

public class CapacityState
{
    public int TeamCapacity { get; set; }

    public int MaxChatSessionQueueLength { get; set; }

    public int MaxOverflowQueueLength { get; set; } = 36;

    public List<Guid> ActiveAgentIds { get; set; } = new();
}
