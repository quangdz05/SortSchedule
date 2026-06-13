using SortSchedule.Domain.Enums;

namespace SortSchedule.Domain.Entities;

public sealed class ScheduleConflict
{
    public int Id { get; init; }

    public int ScheduleId { get; init; }

    public ConflictType ConflictType { get; init; }

    public ConflictLevel Level { get; init; }

    /// <summary>
    /// IDs các entity liên quan đến conflict (lesson IDs, teacher IDs, v.v.)
    /// </summary>
    public List<int> AffectedEntityIds { get; init; } = [];

    public string Description { get; init; } = string.Empty;
}
