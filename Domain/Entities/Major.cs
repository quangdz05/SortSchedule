namespace SortSchedule.Domain.Entities;

public sealed class Major
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public int FacultyId { get; init; }
}
