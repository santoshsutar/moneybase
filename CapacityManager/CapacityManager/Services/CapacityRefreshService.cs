using CapacityManager.Models;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;

namespace CapacityManager.Services;

public class CapacityRefreshService : BackgroundService
{
    private readonly ConcurrentDictionary<Guid, AgentState> _agents;
    private readonly IMemoryCache _cache;
    private readonly ILogger<CapacityRefreshService> _logger;

    public CapacityRefreshService(
        ConcurrentDictionary<Guid, AgentState> agents,
        IMemoryCache cache,
        ILogger<CapacityRefreshService> logger)
    {
        _agents = agents;
        _cache = cache;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(30000, stoppingToken); // 30s

            var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(5.5)); // IST
            var currentHour = now.Hour;
            

            // Update agent statuses
            foreach (var agent in _agents.Values)
            {
                int shiftEndHour = (agent.ShiftStartHour + 8) % 24;
                if (currentHour >= shiftEndHour)
                    agent.Status = AgentStatus.FinishingOnly;
                else if (currentHour >= agent.ShiftStartHour)
                    agent.Status = AgentStatus.Active;
                else
                    agent.Status = AgentStatus.Offline;
            }

            // Calculate capacity
            var activeAgents = _agents.Values.Where(a => a.Status == AgentStatus.Active).ToList();
            var teamCapacity = activeAgents.Sum(a => a.MaxChats);
            var maxChatSessionQueue = (int)(teamCapacity * 1.5);

            _cache.Set("TeamCapacity", teamCapacity, TimeSpan.FromMinutes(1));
            _cache.Set("MaxChatSessionQueueLength", maxChatSessionQueue, TimeSpan.FromMinutes(1));
            _cache.Set("ActiveAgentIds", activeAgents.Select(a => a.AgentId).ToList(), TimeSpan.FromMinutes(1));

            _logger.LogInformation("Capacity refreshed: TeamCapacity={TeamCapacity}, MaxQueue={MaxQueue}",
                teamCapacity, maxChatSessionQueue);
        }
    }
}
