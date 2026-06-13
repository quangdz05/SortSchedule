using Shared.Common;
using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Application.Abstractions.Repositories;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;
using SortSchedule.Domain.Extensions;

namespace SortSchedule.Application.Services;

public sealed class InputValidator : IInputValidator
{
    public Result<bool> Validate(Schedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        var errors = new List<string>();

        ValidateBasicData(schedule, errors);
        ValidateTeacherWindows(schedule, errors);
        ValidateLessonsHaveAssignableSlot(schedule, errors);
        ValidateCourseSectionsHaveTeachers(schedule, errors);

        if (errors.Count > 0)
        {
            return Result<bool>.FailureResult(
                string.Join("; ", errors),
                errorCode: "VALIDATION_FAILED");
        }

        return Result<bool>.SuccessResult(true, "Validation passed.");
    }

    private static void ValidateBasicData(Schedule schedule, List<string> errors)
    {
        if (schedule.Lessons.Count == 0)
            errors.Add("Schedule has no Lessons to assign.");

        if (schedule.Rooms.Count == 0 && schedule.Lessons.Any(static l => l.DeliveryMode != DeliveryMode.Online))
            errors.Add("Schedule has offline Lessons but no Rooms.");

        if (schedule.TimeSlots.Count == 0)
            errors.Add("Schedule has no TimeSlots.");

        // Ensure no TimeSlot spans across lunch break (11:50–13:00)
        var lunchConflictSlots = schedule.TimeSlots
            .Where(ScheduleExtensions.IsLunchBreak)
            .Select(static ts => $"TimeSlot {ts.Id} ({ts.StartTime}–{ts.EndTime})")
            .ToList();

        if (lunchConflictSlots.Count > 0)
            errors.Add($"The following TimeSlots span the Lunch Break (12:30–13:00): {string.Join(", ", lunchConflictSlots)}.");

        // Validate all lesson CourseSections exist (if v2.0 mode)
        var allSectionIds = schedule.CourseSections.Select(static cs => cs.Id).ToHashSet();
        var missingSections = schedule.Lessons
            .Where(l => l.CourseSectionId != 0 && !allSectionIds.Contains(l.CourseSectionId))
            .Select(l => l.CourseSectionId)
            .Distinct()
            .ToList();

        if (missingSections.Count > 0)
            errors.Add($"Lessons reference missing CourseSections: {string.Join(", ", missingSections)}.");
    }

    private static void ValidateTeacherWindows(Schedule schedule, List<string> errors)
    {
        var lessonTeacherIds = schedule.Lessons
            .SelectMany(l => schedule.GetAllTeachers(l).Select(static t => t.Id))
            .ToHashSet();

        if (lessonTeacherIds.Count == 0) return;

        var windowsByTeacherId = schedule.AvailableWindows
            .Where(static w => w.EntityType == AvailableWindowEntityType.Teacher)
            .GroupBy(static w => w.EntityId)
            .ToDictionary(static g => g.Key, static g => g.Count());

        foreach (var teacher in schedule.Teachers.Where(t => lessonTeacherIds.Contains(t.Id)))
        {
            if (!windowsByTeacherId.ContainsKey(teacher.Id))
                errors.Add($"Teacher '{teacher.Name}' (Id={teacher.Id}) has no AvailableWindows registered.");
        }
    }

    private static void ValidateLessonsHaveAssignableSlot(Schedule schedule, List<string> errors)
    {
        // Minimal check: enough time slots to accommodate distinct lessons
        // (more nuanced checks happen during solver)
        var offlineLessons = schedule.Lessons
            .Count(static l => l.DeliveryMode != DeliveryMode.Online);

        if (offlineLessons > schedule.TimeSlots.Count * schedule.Rooms.Count && schedule.Rooms.Count > 0)
        {
            errors.Add($"Not enough TimeSlot×Room combinations ({schedule.TimeSlots.Count}×{schedule.Rooms.Count}) " +
                       $"to assign {offlineLessons} offline lessons without conflicts.");
        }
    }

    private static void ValidateCourseSectionsHaveTeachers(Schedule schedule, List<string> errors)
    {
        if (schedule.CourseSections.Count == 0) return;

        var allTeacherIds = schedule.Teachers.Select(static t => t.Id).ToHashSet();

        foreach (var section in schedule.CourseSections)
        {
            if (section.SectionTeachers.Count == 0)
            {
                errors.Add($"CourseSection {section.Id} (CourseId={section.CourseId}) has no SectionTeachers assigned.");
                continue;
            }

            foreach (var st in section.SectionTeachers)
            {
                if (!allTeacherIds.Contains(st.TeacherId))
                    errors.Add($"SectionTeacher {st.Id} references unknown TeacherId={st.TeacherId} " +
                               $"(CourseSectionId={st.CourseSectionId}).");
            }
        }
    }
}
