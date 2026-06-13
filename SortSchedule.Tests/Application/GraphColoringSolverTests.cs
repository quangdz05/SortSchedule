using SortSchedule.Application.Services;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;

namespace SortSchedule.Tests.Application;

public sealed class GraphColoringSolverTests
{
    private static GraphColoringSolver CreateSolver()
    {
        return new GraphColoringSolver(new ScheduleScorer());
    }

    [Fact]
    public void Solve_ShouldAssignAllLessons_WhenSufficientSlotsExist()
    {
        var schedule = TestScheduleFactory.CreateBaseSchedule();
        var solver = CreateSolver();

        var result = solver.Solve(schedule);

        Assert.All(result.Lessons, lesson =>
        {
            Assert.True(lesson.TimeSlotId.HasValue, $"Lesson {lesson.Id} should have a TimeSlot.");
            Assert.True(lesson.RoomId.HasValue, $"Lesson {lesson.Id} should have a Room.");
        });
    }

    [Fact]
    public void Solve_ShouldNotAssignSameTeacherToSameSlot()
    {
        var schedule = TestScheduleFactory.CreateBaseSchedule();
        var solver = CreateSolver();

        var result = solver.Solve(schedule);

        var conflicts = result.Lessons
            .Where(static l => l.TimeSlotId.HasValue)
            .GroupBy(static l => (l.TeacherId, l.TimeSlotId))
            .Where(static g => g.Count() > 1)
            .ToList();

        Assert.Empty(conflicts);
    }

    [Fact]
    public void Solve_ShouldNotAssignSameStudentGroupToSameSlot()
    {
        var schedule = TestScheduleFactory.CreateBaseSchedule();
        var solver = CreateSolver();

        var result = solver.Solve(schedule);

        var conflicts = result.Lessons
            .Where(static l => l.TimeSlotId.HasValue)
            .GroupBy(static l => (l.StudentGroupId, l.TimeSlotId))
            .Where(static g => g.Count() > 1)
            .ToList();

        Assert.Empty(conflicts);
    }

    [Fact]
    public void Solve_ShouldSkipLunchBreakSlots()
    {
        var schedule = TestScheduleFactory.CreateBaseSchedule();
        // Add a lunch slot
        schedule.TimeSlots.Add(new TimeSlot
        {
            Id = 99,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(12, 0),
            EndTime = new TimeOnly(13, 0)
        });

        var solver = CreateSolver();
        var result = solver.Solve(schedule);

        Assert.All(result.Lessons, lesson =>
        {
            if (!lesson.TimeSlotId.HasValue) return;
            Assert.NotEqual(99, lesson.TimeSlotId.Value);
        });
    }

    [Fact]
    public void Solve_ShouldRespectIsPinnedLessons()
    {
        var schedule = TestScheduleFactory.CreateBaseSchedule();
        // Replace lesson 1 with a pinned version
        var original = schedule.Lessons[0];
        schedule.Lessons[0] = new Lesson
        {
            Id = original.Id,
            TeacherId = original.TeacherId,
            StudentGroupId = original.StudentGroupId,
            SubjectId = original.SubjectId,
            RequiredRoomType = original.RequiredRoomType,
            DeliveryMode = original.DeliveryMode,
            TimeSlotId = 3,
            RoomId = 2,
            IsPinned = true
        };

        var solver = CreateSolver();
        var result = solver.Solve(schedule);

        var resultPinned = result.Lessons.First(static l => l.Id == 1);
        Assert.Equal(3, resultPinned.TimeSlotId);
        Assert.Equal(2, resultPinned.RoomId);
    }

    [Fact]
    public void Solve_ShouldRespectGuestTeacherAvailableWindow()
    {
        var schedule = TestScheduleFactory.CreateBaseSchedule();

        // Replace Teacher 1 with a Guest version
        schedule.Teachers[0] = new Teacher
        {
            Id = 1,
            Name = "T1",
            TeacherType = TeacherType.Guest
        };

        // Guest only available Tuesday 08:00-10:00
        schedule.AvailableWindows.Add(new AvailableWindow
        {
            Id = 1,
            EntityType = AvailableWindowEntityType.Teacher,
            EntityId = 1,
            DayOfWeek = DayOfWeek.Tuesday,
            StartTime = new TimeSpan(8, 0, 0),
            EndTime = new TimeSpan(10, 0, 0),
            IsLocked = false
        });

        // Add Tuesday slots
        schedule.TimeSlots.Add(new TimeSlot { Id = 10, DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(9, 0) });
        schedule.TimeSlots.Add(new TimeSlot { Id = 11, DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(10, 0) });

        var solver = CreateSolver();
        var result = solver.Solve(schedule);

        // Lessons taught by guest teacher 1 should be on Tuesday slots only
        var guestLessons = result.Lessons.Where(l => l.TeacherId == 1 && l.TimeSlotId.HasValue).ToList();
        foreach (var lesson in guestLessons)
        {
            var slot = result.TimeSlots.First(s => s.Id == lesson.TimeSlotId!.Value);
            Assert.Equal(DayOfWeek.Tuesday, slot.DayOfWeek);
        }
    }

    [Fact]
    public void Solve_ShouldRespectResidentTeacherAvailableWindow()
    {
        var schedule = TestScheduleFactory.CreateBaseSchedule();

        schedule.AvailableWindows.Add(new AvailableWindow
        {
            Id = 1,
            EntityType = AvailableWindowEntityType.Teacher,
            EntityId = 1,
            DayOfWeek = DayOfWeek.Tuesday,
            StartTime = new TimeSpan(8, 0, 0),
            EndTime = new TimeSpan(10, 0, 0)
        });

        schedule.TimeSlots.Add(new TimeSlot { Id = 10, DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(9, 0) });
        schedule.TimeSlots.Add(new TimeSlot { Id = 11, DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(10, 0) });

        var result = CreateSolver().Solve(schedule);

        var residentLessons = result.Lessons.Where(l => l.TeacherId == 1 && l.TimeSlotId.HasValue).ToList();
        Assert.NotEmpty(residentLessons);
        foreach (var lesson in residentLessons)
        {
            var slot = result.TimeSlots.First(s => s.Id == lesson.TimeSlotId!.Value);
            Assert.Equal(DayOfWeek.Tuesday, slot.DayOfWeek);
        }
    }

    [Fact]
    public void Solve_ShouldRequireAvailableWindowForFullLessonDuration()
    {
        var schedule = new Schedule
        {
            Teachers = [new Teacher { Id = 1, Name = "T1" }],
            Rooms = [new Room { Id = 1, Name = "R1", Capacity = 40, RoomType = RoomType.Theory }],
            StudentGroups = [new StudentGroup { Id = 1, Name = "G1", Size = 30 }],
            Subjects = [new Subject { Id = 1, Name = "Math" }],
            TimeSlots =
            [
                new TimeSlot { Id = 1, DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(9, 0) },
                new TimeSlot { Id = 2, DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(10, 0) }
            ],
            Lessons =
            [
                new Lesson { Id = 1, TeacherId = 1, StudentGroupId = 1, SubjectId = 1, RequiredRoomType = RoomType.Theory, DeliveryMode = DeliveryMode.Offline, SessionDuration = 2 }
            ],
            AvailableWindows =
            [
                new AvailableWindow
                {
                    Id = 1,
                    EntityType = AvailableWindowEntityType.Teacher,
                    EntityId = 1,
                    DayOfWeek = DayOfWeek.Tuesday,
                    StartTime = new TimeSpan(8, 0, 0),
                    EndTime = new TimeSpan(9, 0, 0)
                }
            ]
        };

        var result = CreateSolver().Solve(schedule);

        Assert.Null(result.Lessons[0].TimeSlotId);
        Assert.True(result.Lessons[0].IsAutoPlaceFailed);
    }

    [Fact]
    public void Solve_ShouldProducePositiveHardScore_WhenSufficientData()
    {
        var schedule = TestScheduleFactory.CreateBaseSchedule();
        var solver = CreateSolver();
        var result = solver.Solve(schedule);

        // With enough slots and rooms, hard score should be 0 (no violations)
        Assert.Equal(0, result.Score.HardScore);
    }
}
