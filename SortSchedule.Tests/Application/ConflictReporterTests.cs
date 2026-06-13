using SortSchedule.Application.Services;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;

namespace SortSchedule.Tests.Application;

public sealed class ConflictReporterTests
{
    [Fact]
    public void Analyze_ShouldReportGuestNoSlotOnlyForReferencedGuestTeachers()
    {
        var schedule = new Schedule
        {
            Teachers =
            [
                new Teacher { Id = 1, Name = "Referenced guest", TeacherType = TeacherType.Guest },
                new Teacher { Id = 2, Name = "Unused guest", TeacherType = TeacherType.Guest }
            ],
            TimeSlots = [new TimeSlot { Id = 1, DayOfWeek = DayOfWeek.Monday, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(9, 0) }],
            Lessons =
            [
                new Lesson { Id = 1, TeacherId = 1, StudentGroupId = 1, SubjectId = 1, DeliveryMode = DeliveryMode.Online, SessionDuration = 1 }
            ]
        };

        var conflicts = new ConflictReporter().Analyze(schedule);
        var guestNoSlot = conflicts.Where(static c => c.ConflictType == ConflictType.GuestNoSlot).ToList();

        Assert.Single(guestNoSlot);
        Assert.Equal([1], guestNoSlot[0].AffectedEntityIds);
    }
}
