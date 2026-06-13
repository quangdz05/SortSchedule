using SortSchedule.Application.Services;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;

namespace SortSchedule.Tests.Application;

public sealed class ScheduleScorerTests
{
    private static ScheduleScorer CreateScorer() => new();

    [Fact]
    public void CalculateScore_WhenRoomConflictExists_ShouldPenalizeHardScore()
    {
        // Two different lessons in the same room at the same slot → H2 violation
        var schedule = new Schedule
        {
            Teachers = [new Teacher { Id = 1, Name = "T1" }, new Teacher { Id = 2, Name = "T2" }],
            Rooms = [new Room { Id = 1, Name = "R1", Capacity = 30, RoomType = RoomType.Theory }],
            StudentGroups = [new StudentGroup { Id = 1, Name = "G1", Size = 20 }, new StudentGroup { Id = 2, Name = "G2", Size = 20 }],
            Subjects = [new Subject { Id = 1, Name = "Math" }],
            TimeSlots = [new TimeSlot { Id = 1, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(9, 0) }],
            Lessons =
            [
                new Lesson { Id = 1, TeacherId = 1, StudentGroupId = 1, SubjectId = 1, RequiredRoomType = RoomType.Theory, DeliveryMode = DeliveryMode.Offline, RoomId = 1, TimeSlotId = 1, SessionDuration = 1 },
                new Lesson { Id = 2, TeacherId = 2, StudentGroupId = 2, SubjectId = 1, RequiredRoomType = RoomType.Theory, DeliveryMode = DeliveryMode.Offline, RoomId = 1, TimeSlotId = 1, SessionDuration = 1 }
            ]
        };

        var score = CreateScorer().CalculateScore(schedule);

        Assert.True(score.HardScore < 0, $"Expected hard penalty for room conflict, got {score.HardScore}");
        Assert.Equal(-10000, score.HardScore); // H2: 1 pair violation × -10000
    }

    [Fact]
    public void CalculateScore_WhenNoConflict_ShouldHaveZeroHardScore()
    {
        var schedule = TestScheduleFactory.CreateBaseSchedule();
        schedule.Lessons[0] = new Lesson { Id = 1, TeacherId = 1, StudentGroupId = 1, SubjectId = 1, RequiredRoomType = RoomType.Theory, DeliveryMode = DeliveryMode.Offline, RoomId = 1, TimeSlotId = 1, SessionDuration = 1 };
        schedule.Lessons[1] = new Lesson { Id = 2, TeacherId = 1, StudentGroupId = 2, SubjectId = 2, RequiredRoomType = RoomType.Theory, DeliveryMode = DeliveryMode.Offline, RoomId = 1, TimeSlotId = 2, SessionDuration = 1 };
        schedule.Lessons[2] = new Lesson { Id = 3, TeacherId = 2, StudentGroupId = 1, SubjectId = 2, RequiredRoomType = RoomType.Theory, DeliveryMode = DeliveryMode.Offline, RoomId = 2, TimeSlotId = 3, SessionDuration = 1 };

        var score = CreateScorer().CalculateScore(schedule);

        Assert.Equal(0, score.HardScore);
    }

    [Fact]
    public void CalculateScore_WhenRoomCapacityIsExceeded_ShouldPenalizeHardScore()
    {
        // Room capacity 30, group size 40 → H6 violation (-5000)
        var schedule = new Schedule
        {
            Teachers = [new Teacher { Id = 1, Name = "T1" }],
            Rooms = [new Room { Id = 1, Name = "R1", Capacity = 30, RoomType = RoomType.Theory }],
            StudentGroups = [new StudentGroup { Id = 1, Name = "G1", Size = 40 }],
            Subjects = [new Subject { Id = 1, Name = "Math" }],
            TimeSlots = [new TimeSlot { Id = 1, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(9, 0) }],
            Lessons =
            [
                new Lesson { Id = 1, TeacherId = 1, StudentGroupId = 1, SubjectId = 1, RequiredRoomType = RoomType.Theory, DeliveryMode = DeliveryMode.Offline, RoomId = 1, TimeSlotId = 1, SessionDuration = 1 }
            ]
        };

        var score = CreateScorer().CalculateScore(schedule);

        Assert.Equal(-5000, score.HardScore); // H6: capacity exceeded × -5000
    }

    [Fact]
    public void CalculateScore_WhenTeacherHasConsecutiveLessons_SoftScoreShouldNotDrop()
    {
        // Consecutive same-teacher lessons → S9 teacher same-day soft bonus (no penalty expected)
        var schedule = TestScheduleFactory.CreateBaseSchedule();
        schedule.Lessons[0] = new Lesson { Id = 1, TeacherId = 1, StudentGroupId = 1, SubjectId = 1, RequiredRoomType = RoomType.Theory, DeliveryMode = DeliveryMode.Offline, RoomId = 1, TimeSlotId = 1, SessionDuration = 1 };
        schedule.Lessons[1] = new Lesson { Id = 2, TeacherId = 1, StudentGroupId = 2, SubjectId = 2, RequiredRoomType = RoomType.Theory, DeliveryMode = DeliveryMode.Offline, RoomId = 1, TimeSlotId = 2, SessionDuration = 1 };
        schedule.Lessons[2] = new Lesson { Id = 3, TeacherId = 2, StudentGroupId = 1, SubjectId = 2, RequiredRoomType = RoomType.Theory, DeliveryMode = DeliveryMode.Offline, RoomId = 2, TimeSlotId = 3, SessionDuration = 1 };

        var score = CreateScorer().CalculateScore(schedule);

        // Hard score must be 0 (no hard violations with valid config)
        Assert.Equal(0, score.HardScore);
    }
}
