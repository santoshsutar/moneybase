using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;
using CapacityManager.Models;

namespace CapacityManager.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly ConcurrentDictionary<Guid, SessionState> _sessions;
    private readonly Queues _queues;
    private readonly IMemoryCache _cache;
    private readonly ILogger<ChatController> _logger;

    public ChatController(
        ConcurrentDictionary<Guid, SessionState> sessions,
        Queues queues,
        IMemoryCache cache,
        ILogger<ChatController> logger)
    {
        _sessions = sessions;
        _queues = queues;
        _cache = cache;
        _logger = logger;
    }

    [HttpPost]
    public IActionResult CreateChat()
    {
        var sessionId = Guid.NewGuid();
        var session = new SessionState
        {
            SessionId = sessionId,
            Status = SessionStatus.Queued,
            PollMissedCount = 0,
            CreatedAt = DateTimeOffset.UtcNow,
            LastHeartbeat = DateTimeOffset.UtcNow
        };
        _sessions[sessionId] = session;

        if (_cache.TryGetValue("MaxChatSessionQueueLength", out int maxChatSessionQueue)
            && _queues.ChatSessionQueue.Count < maxChatSessionQueue)
        {
            _queues.ChatSessionQueue.Enqueue(sessionId);
            _logger.LogInformation("Enqueued {SessionId} to ChatSessionQueue", sessionId);
            return Ok(new { sessionId, status = "queued_chat_session" });
        }

        if (IsOfficeHours()
            && _cache.TryGetValue("MaxOverflowQueueLength", out int maxOverflowQueue)
            && _queues.OverflowQueue.Count < maxOverflowQueue)
        {
            session.QueueType = QueueType.Overflow;
            _queues.OverflowQueue.Enqueue(sessionId);
            _logger.LogInformation("Enqueued {SessionId} to OverflowQueue", sessionId);
            return Ok(new { sessionId, status = "queued_overflow" });
        }

        _logger.LogWarning("All queues full, rejected {SessionId}", sessionId);
        return StatusCode(503, new { error = "All queues full" });
    }

    [HttpGet("{id}")]
    public IActionResult PollChat(Guid id)
    {
        if (!_sessions.TryGetValue(id, out var session))
        {
            return NotFound("Session not found");
        }

        session.PollMissedCount = 0;
        session.LastHeartbeat = DateTimeOffset.UtcNow;

        return Ok(new
        {
            status = session.Status.ToString().ToLower(),
            assignedAgentId = session.AssignedAgentId,
            pollMissedCount = 0,
            lastHeartbeat = session.LastHeartbeat
        });
    }

    private static bool IsOfficeHours()
    {
        var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(5.5)); // IST
        return now.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Tuesday or DayOfWeek.Wednesday
            or DayOfWeek.Thursday or DayOfWeek.Friday
            && now.Hour >= 9 && now.Hour < 18;
    }
}
