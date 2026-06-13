using SortSchedule.Domain.Enums;

namespace SortSchedule.Domain.Entities;

public sealed class Lesson
{
    public int Id { get; init; }

    // === Legacy fields — giữ để solver hiện tại không hỏng, sẽ bỏ ở Sprint 2 ===
    public int TeacherId { get; init; }

    public int StudentGroupId { get; init; }

    public int SubjectId { get; init; }

    public RoomType? RequiredRoomType { get; init; }

    public DeliveryMode DeliveryMode { get; init; }

    public int CourseSectionId { get; init; }

    public int SessionIndex { get; init; }


    public bool IsPinned { get; init; }
    public int SessionDuration { get; init; } = 2;

    public int? RoomId { get; set; }

    public int? TimeSlotId { get; set; }

    /// <summary>
    /// Flag đánh dấu lesson mà solver không thể tự động xếp lịch.
    /// Khi true, FE hiển thị lesson này để người dùng xếp tay.
    /// </summary>
    public bool IsAutoPlaceFailed { get; set; }

    public Lesson Clone() => new()
    {
        Id = Id,
        TeacherId = TeacherId,
        StudentGroupId = StudentGroupId,
        SubjectId = SubjectId,
        RequiredRoomType = RequiredRoomType,
        DeliveryMode = DeliveryMode,
        CourseSectionId = CourseSectionId,
        SessionIndex = SessionIndex,
        IsPinned = IsPinned,
        SessionDuration = SessionDuration,
        RoomId = RoomId,
        TimeSlotId = TimeSlotId,
        IsAutoPlaceFailed = IsAutoPlaceFailed
    };
}

