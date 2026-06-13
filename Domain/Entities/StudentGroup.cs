namespace SortSchedule.Domain.Entities;

public sealed class StudentGroup
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public int Size { get; init; }

    public int MajorId { get; init; }

    /// <summary>Academic year (2, 3, 4) parsed from group name e.g. BCSE-Y3 → 3. Null if not year-specific.</summary>
    public int? Year { get; init; }
}
