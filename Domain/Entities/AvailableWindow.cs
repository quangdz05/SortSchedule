using SortSchedule.Domain.Enums;

namespace SortSchedule.Domain.Entities;

public sealed class AvailableWindow
{
    public int Id { get; init; }

    /// <summary>
    /// Loại entity sở hữu window này (Teacher, Room, hoặc StudentGroup).
    /// </summary>
    public AvailableWindowEntityType EntityType { get; init; }

    /// <summary>
    /// ID của entity sở hữu (tùy theo EntityType).
    /// </summary>
    public int EntityId { get; init; }

    public DayOfWeek DayOfWeek { get; init; }

    public TimeSpan StartTime { get; init; }

    public TimeSpan EndTime { get; init; }

    /// <summary>
    /// true = Admin đã khóa, không cho thay đổi trước khi chạy solver.
    /// </summary>
    public bool IsLocked { get; init; }
}
