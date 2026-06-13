namespace SortSchedule.Domain.Entities;

public sealed class CurriculumEntry
{
    public int Id { get; init; }

    public int MajorId { get; init; }

    public int CourseId { get; init; }

    public int Semester { get; init; }
}
