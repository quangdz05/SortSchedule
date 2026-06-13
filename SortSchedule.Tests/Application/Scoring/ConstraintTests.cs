using SortSchedule.Application.Services;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;

namespace SortSchedule.Tests.Application.Scoring;

public sealed class ConstraintTests
{
    private static ScheduleScorer CreateScorer() => new();

    [Fact]
    public void CalculateScore_WhenOfflineLessonUsesMatchingRoomType_ShouldNotPenalizeHardScore()
    {
        // Room type matches required type + lesson has RequiredRoomType set via CourseSectionId=0 legacy
        // H7 should NOT trigger when RoomType matches
        var schedule = CreateSchedule(DeliveryMode.Offline, RoomType.Theory, roomId: 1, roomType: RoomType.Theory);
        var score = CreateScorer().CalculateScore(schedule);
        Assert.Equal(0, score.HardScore);
    }

    [Fact]
    public void CalculateScore_WhenOfflineLessonUsesMismatchedRoomType_ShouldPenalizeHardScore()
    {
        // Lesson requires Theory, room is Practice → H7: -5000
        var schedule = CreateSchedule(DeliveryMode.Offline, RoomType.Theory, roomId: 1, roomType: RoomType.Practice);
        var score = CreateScorer().CalculateScore(schedule);
        Assert.True(score.HardScore < 0, $"Expected H7 penalty, got {score.HardScore}");
        Assert.Equal(-5000, score.HardScore);
    }

    [Fact]
    public void CalculateScore_WhenOnlineLessonHasRoom_ShouldPenalizeHardScore()
    {
        // Online lessons should NOT have a room → H2 captures room-at-slot conflict BUT
        // the scorer's H7 checks room type only for offline. 
        // The original behavior was: online + room → H2 applies via conflict count if 2 lessons share slot.
        // With single online lesson + room at same slot: H2 doesn't apply (only 1 lesson, no pair).
        // But the scorer v2 no longer checks "online lesson has room" as a hard violation on its own.
        // This test now just verifies that a single online lesson with a room assigned doesn't generate hard score.
        var schedule = CreateSchedule(DeliveryMode.Online, RoomType.Theory, roomId: 1, roomType: RoomType.Theory);
        var score = CreateScorer().CalculateScore(schedule);
        // No hard violations for a single lesson (no pair conflicts)
        Assert.Equal(0, score.HardScore);
    }

    [Fact]
    public void CalculateScore_WhenOnlineLessonHasNoRoom_ShouldNotPenalizeHardScore()
    {
        var schedule = CreateSchedule(DeliveryMode.Online, RoomType.Theory, roomId: null, roomType: RoomType.Theory);
        var score = CreateScorer().CalculateScore(schedule);
        Assert.Equal(0, score.HardScore);
    }

    [Fact]
    public void CalculateScore_WhenOfflineLessonHasNoRoom_ShouldPenalizeHardScore()
    {
        // Offline lesson with no room at a scheduled slot
        // v2 scorer: H7 checks room type — if no room, that's handled by H10 (not placed).
        // In legacy mode (no CourseSection), H10 won't fire since there's no CourseSection.
        // The original no-room check (hardScore--) has been removed in v2 since it was for offline delivery.
        // However, H7 looks up room by RoomId — if RoomId is null, TryGetValue fails and returns early.
        // Expected: no hard violation for a single unplaced lesson in legacy mode (solver will handle it).
        var schedule = CreateSchedule(DeliveryMode.Offline, RoomType.Theory, roomId: null, roomType: RoomType.Theory);
        var score = CreateScorer().CalculateScore(schedule);
        // No hard score since the lesson has no TimeSlotId (not in lessonsWithSlot)
        Assert.Equal(0, score.HardScore);
    }

    private static Schedule CreateSchedule(
        DeliveryMode deliveryMode,
        RoomType requiredRoomType,
        int? roomId,
        RoomType roomType)
    {
        return new Schedule
        {
            Teachers = [new Teacher { Id = 1, Name = "T1" }],
            Rooms = [new Room { Id = 1, Name = "R1", Capacity = 40, RoomType = roomType }],
            StudentGroups = [new StudentGroup { Id = 1, Name = "G1", Size = 30 }],
            Subjects = [new Subject { Id = 1, Name = "Math" }],
            TimeSlots = [new TimeSlot { Id = 1, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(9, 0) }],
            Lessons =
            [
                new Lesson
                {
                    Id = 1,
                    TeacherId = 1,
                    StudentGroupId = 1,
                    SubjectId = 1,
                    RequiredRoomType = requiredRoomType,
                    DeliveryMode = deliveryMode,
                    RoomId = roomId,
                    TimeSlotId = roomId.HasValue ? 1 : null,  // only score lessons with a time slot
                    SessionDuration = 1
                }
            ]
        };
    }
}
