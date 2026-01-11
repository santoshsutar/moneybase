

namespace CapacityManager.Models;

public class AgentState
{
    
    public Guid AgentId { get; set; } = Guid.NewGuid();

    public Seniority Seniority { get; set; }

    public int MaxChats { get; set; }

    public int CurrentChats { get; set; } = 0;

    public AgentStatus Status { get; set; } = AgentStatus.Offline;

    public int ShiftStartHour { get; set; }

    public string TeamId { get; set; } = string.Empty;
}
public enum Seniority
{
    Junior,
    Mid,
    Senior,
    Lead
}

public enum AgentStatus
{
    Active,
    FinishingOnly,
    Offline
}