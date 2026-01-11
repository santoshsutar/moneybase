using System.Collections.Concurrent;
using CapacityManager.Models;

namespace CapacityManager.Services;

public class MonitorService : BackgroundService
{
    private readonly ConcurrentDictionary<Guid, SessionState> _sessions;
    private readonly ConcurrentDictionary<Guid, AgentState> _agents;
    private readonly ILogger<MonitorService> _logger;

    public MonitorService(
        ConcurrentDictionary<Guid, SessionState> sessions,
        ConcurrentDictionary<Guid, AgentState> agents,
        ILogger<MonitorService> logger)
    {
        _sessions = sessions;
        _agents = agents;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken); // 1s interval

            var expiredSessions = _sessions.Values
                .Where(s => (s.Status == SessionStatus.Queued || s.Status == SessionStatus.Assigned)
                         && s.PollMissedCount >= 3)
                .ToList();

            foreach (var session in expiredSessions)
            {
                if (_sessions.TryGetValue(session.SessionId, out var currentSession))
                {
                    currentSession.Status = SessionStatus.Inactive;

                    if (currentSession.AssignedAgentId.HasValue
                        && _agents.TryGetValue(currentSession.AssignedAgentId.Value, out var agent))
                    {
                        agent.CurrentChats = Math.Max(0, agent.CurrentChats - 1);
                        _logger.LogInformation("Freed agent {AgentId} from inactive session {SessionId}",
                            currentSession.AssignedAgentId, session.SessionId);
                    }
                }
            }
        }
    }
}
