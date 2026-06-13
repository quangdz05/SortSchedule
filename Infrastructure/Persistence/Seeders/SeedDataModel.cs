namespace SortSchedule.Infrastructure.Persistence.Seeders;

public sealed class SeedData
{
    public List<SeedFaculty> Faculties { get; init; } = [];
    public List<SeedMajor> Majors { get; init; } = [];
    public List<SeedTeacher> Teachers { get; init; } = [];
    public List<SeedRoom> Rooms { get; init; } = [];
    public List<SeedSubject> Subjects { get; init; } = [];
    public List<SeedCourse> Courses { get; init; } = [];
    public List<SeedStudentGroup> StudentGroups { get; init; } = [];
    public List<SeedTimeSlot> TimeSlots { get; init; } = [];
    public List<SeedCourseSection> CourseSections { get; init; } = [];
    public List<SeedCurriculumEntry> CurriculumEntries { get; init; } = [];
    public List<SeedAvailableWindow> AvailableWindows { get; init; } = [];
}

public sealed record SeedFaculty(string Name);
public sealed record SeedMajor(string Name, string FacultyName);
public sealed record SeedTeacher(string Name, int TeacherType, string? Timezone, int MaxSlotsPerWeek);
public sealed record SeedRoom(string Name, int Capacity, int RoomType);
public sealed record SeedSubject(string Name, int? RequiredRoomType);
public sealed record SeedCourse(string Name, int? RequiredRoomType, int CourseType, int SessionsPerWeek, int SessionsPerSession, int DeliveryMode);

/// <summary>
/// Hỗ trợ cả 2 format:
///   - Format mới (ID-based): MajorId được cung cấp trực tiếp.
///   - Format cũ (name-based): MajorName dùng để tra cứu.
/// </summary>
public sealed class SeedStudentGroup
{
    public string Name { get; init; } = string.Empty;
    public int Size { get; init; }
    public int? MajorId { get; init; }         // Format mới
    public string? MajorName { get; init; }    // Format cũ (backward compat)
    public int? Year { get; init; }
}

/// <summary>
/// Format mới (ID-based): dùng CourseId và StudentGroupsId thay vì tên.
/// </summary>
public sealed class SeedCourseSection
{
    public int Id { get; init; }
    public int CourseId { get; init; }
    public List<int> StudentGroupsId { get; init; } = [];
    public List<SeedSectionTeacher> SectionTeachers { get; init; } = [];

    // Backward compat (format cũ dùng tên)
    public string? CourseName { get; init; }
    public string? SectionCode { get; init; }
    public List<string> StudentGroupNames { get; init; } = [];
    public List<string> TeacherNames { get; init; } = [];
}

public sealed class SeedSectionTeacher
{
    public int TeacherId { get; init; }
    public int? SessionIndex { get; init; }
    public int Role { get; init; }
}

public sealed record SeedTimeSlot(int DayOfWeek, string StartTime, string EndTime);

public sealed record SeedCurriculumEntry(string MajorName, string CourseName, int Semester);

/// <summary>
/// Format mới: dùng EntityType + EntityId (int) thay vì TeacherName (string).
/// </summary>
public sealed class SeedAvailableWindow
{
    public int EntityType { get; init; }
    public int EntityId { get; init; }
    public int DayOfWeek { get; init; }
    public string StartTime { get; init; } = string.Empty;
    public string EndTime { get; init; } = string.Empty;
    public bool IsLocked { get; init; }

    // Backward compat (format cũ)
    public string? TeacherName { get; init; }
}
