namespace SortSchedule.Domain.Entities;

public sealed class CourseSection
{
    public int Id { get; init; }

    public int CourseId { get; init; }

    public string SectionCode { get; init; } = string.Empty;

    public ICollection<StudentGroup> StudentGroups { get; init; } = [];

    public ICollection<SectionTeacher> SectionTeachers { get; init; } = [];
}
