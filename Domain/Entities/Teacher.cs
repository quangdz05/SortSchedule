using SortSchedule.Domain.Enums;

namespace SortSchedule.Domain.Entities;

public sealed class Teacher
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? SpecificRequirements { get; init; }

    public TeacherType TeacherType { get; init; } = TeacherType.Resident;

    /// <summary>
    /// IANA timezone ID, e.g. "Asia/Tokyo". null = mặc định Asia/Ho_Chi_Minh.
    /// </summary>
    public string? Timezone { get; init; }

    public int MaxSlotsPerWeek { get; init; } = 20;
}
