using SortSchedule.Domain.Common;

namespace SortSchedule.Domain.Entities;

public sealed class Schedule
{
    public int Id { get; set; }

    public string Name { get; init; } = string.Empty;

    public List<Teacher> Teachers { get; init; } = [];

    public List<Room> Rooms { get; init; } = [];

    public List<StudentGroup> StudentGroups { get; init; } = [];

    // Legacy — giữ để solver hiện tại không hỏng
    public List<Subject> Subjects { get; init; } = [];

    // V2.0 — sẽ thay thế Subjects khi refactor solver
    public List<Course> Courses { get; init; } = [];

    public List<TimeSlot> TimeSlots { get; init; } = [];

    public List<Lesson> Lessons { get; init; } = [];

    public List<CourseSection> CourseSections { get; init; } = [];

    public List<AvailableWindow> AvailableWindows { get; init; } = [];

    public List<LecturerConstraint> LecturerConstraints { get; init; } = [];

    public List<ScheduleConflict> Conflicts { get; init; } = [];

    public HardSoftScore Score { get; set; } = HardSoftScore.Zero;

    public Schedule DeepClone() => new()
    {
        Teachers = Teachers.ToList(),
        Rooms = Rooms.ToList(),
        StudentGroups = StudentGroups.ToList(),
        Subjects = Subjects.ToList(),
        Courses = Courses.ToList(),
        TimeSlots = TimeSlots.ToList(),
        Lessons = Lessons.Select(static lesson => lesson.Clone()).ToList(),
        CourseSections = CourseSections.ToList(),
        AvailableWindows = AvailableWindows.ToList(),
        LecturerConstraints = LecturerConstraints.ToList(),
        Conflicts = Conflicts.ToList(),
        Score = Score
    };
}

