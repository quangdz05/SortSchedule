using SortSchedule.Domain.Enums;

namespace SortSchedule.Domain.Entities;

public sealed class Course
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public RoomType? RequiredRoomType { get; init; }

    public CourseType CourseType { get; init; } = CourseType.Required;

    public int SessionsPerWeek { get; init; } = 1;

    public int SessionsPerSession { get; init; } = 2;

    public DeliveryMode DeliveryMode { get; init; } = DeliveryMode.Offline;
}
