using System.Collections.Concurrent;

namespace NestDeck.Server.Services;

public class LogEntry
{
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Level { get; set; } = "INFO"; // INFO, WARN, ERROR, SUCCESS
    public string Category { get; set; } = "General";
    public string Message { get; set; } = string.Empty;
}

public interface ILogService
{
    void Log(string level, string category, string message);
    IReadOnlyList<LogEntry> GetRecentLogs(int count = 100);
}

public class LogService : ILogService
{
    private readonly ConcurrentQueue<LogEntry> _logs = new();
    private readonly WebSocketSessionManager _ws;
    private const int MaxLogs = 200;

    public LogService(WebSocketSessionManager ws)
    {
        _ws = ws;
    }

    public void Log(string level, string category, string message)
    {
        var entry = new LogEntry
        {
            Timestamp = DateTime.UtcNow,
            Level = level.ToUpperInvariant(),
            Category = category,
            Message = message
        };

        _logs.Enqueue(entry);
        while (_logs.Count > MaxLogs) _logs.TryDequeue(out _);

        Console.WriteLine($"[{entry.Timestamp:HH:mm:ss}] [{entry.Level}] [{entry.Category}] {entry.Message}");

        // Broadcast to connected web clients
        _ = _ws.BroadcastAsync(new
        {
            type = "log",
            entry
        });
    }

    public IReadOnlyList<LogEntry> GetRecentLogs(int count = 100)
    {
        return _logs.TakeLast(count).ToList();
    }
}
