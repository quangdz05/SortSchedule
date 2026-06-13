using SortSchedule.Domain.Enums;

namespace SortSchedule.Domain.Entities;

public sealed class SectionTeacher
{
    public int Id { get; init; }

    public int CourseSectionId { get; init; }

    public int TeacherId { get; init; }

    /// <summary>
    /// Buổi cụ thể mà GV dạy (1-based). 
    /// null = dạy tất cả buổi hoặc co-teaching cùng buổi với GV khác.
    /// </summary>
    public int? SessionIndex { get; init; }

    public TeacherRole Role { get; init; } = TeacherRole.Main;
}
