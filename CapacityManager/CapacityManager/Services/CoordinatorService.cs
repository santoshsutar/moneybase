using System.Collections.Concurrent;
using System.Collections.Generic;
using CapacityManager.Models;

namespace CapacityManager.Services;

public class CoordinatorService : BackgroundService
{
    private readonly ConcurrentDictionary<Guid, SessionState> _sessions;
    private readonly ConcurrentDictionary<Guid, AgentState> _agents;
    private readonly Queues _queues;
    private readonly ILogger<CoordinatorService> _logger;

    public CoordinatorService(
        ConcurrentDictionary<Guid, SessionState> sessions,
        ConcurrentDictionary<Guid, AgentState> agents,
        Queues queues,
        ILogger<CoordinatorService> logger)
    {
        _sessions = sessions;
        _agents = agents;
        _queues = queues;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(500, stoppingToken); // 500ms interval

            if (_queues.ChatSessionQueue.TryDequeue(out Guid sessionId))
            {
                AssignSession(sessionId);
            }
            else if (_queues.OverflowQueue.TryDequeue(out sessionId))
            {
                AssignSession(sessionId);
            }
        }
    }

    private void AssignSession(Guid sessionId)
    {
        if (!_sessions.TryGetValue(sessionId, out var session)) return;

        var agent = _agents.Values
            .Where(a => a.Status == AgentStatus.Active && a.CurrentChats < a.MaxChats)
            .OrderBy(a => (int)a.Seniority) // Junior=0 → Lead=3
            .FirstOrDefault();

        if (agent != null)
        {
            session.Status = SessionStatus.Assigned;
            session.AssignedAgentId = agent.AgentId;
            agent.CurrentChats++;
            _logger.LogInformation("Assigned {SessionId} to {AgentId}", sessionId, agent.AgentId);
        }
        else
        {
            // Re-enqueue if no agent available
            if (session.QueueType == QueueType.ChatSession)
                _queues.ChatSessionQueue.Enqueue(sessionId);
            else
                _queues.OverflowQueue.Enqueue(sessionId);
        }
    }
}
