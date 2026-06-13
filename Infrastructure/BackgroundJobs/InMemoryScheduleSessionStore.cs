using System.Collections.Concurrent;
using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Domain.Entities;

namespace SortSchedule.Infrastructure.BackgroundJobs;

/// <summary>
/// Singleton in-memory store cho các Schedule đã được giải xong nhưng chưa lưu DB.
/// Key = jobId (string). Session bị xóa sau khi gọi Save thành công.
/// Note: Session mất khi server restart — đây là behavior bình thường.
/// </summary>
public sealed class InMemoryScheduleSessionStore : IScheduleSessionStore
{
    private readonly ConcurrentDictionary<string, Schedule> _sessions 
        = new(StringComparer.OrdinalIgnoreCase);

    public void Store(string sessionId, Schedule schedule)
        => _sessions[sessionId] = schedule;

    public Schedule? Get(string sessionId)
        => _sessions.TryGetValue(sessionId, out var s) ? s : null;

    public void Remove(string sessionId)
        => _sessions.TryRemove(sessionId, out _);
}
