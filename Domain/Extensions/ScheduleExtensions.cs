using SortSchedule.Domain.Entities;

namespace SortSchedule.Domain.Extensions;

/// <summary>
/// Extension methods on Schedule để lookup entities.
/// Dùng trong Solver và Scorer khi cần tra cứu Teacher/StudentGroup qua CourseSection.
/// Fallback về legacy fields nếu CourseSectionId = 0.
/// </summary>
public static class ScheduleExtensions
{
    /// <summary>
    /// Lấy Teacher chính (role = Main) của Lesson.
    /// Lookup qua CourseSection → SectionTeachers nếu CourseSectionId != 0,
    /// fallback về lesson.TeacherId (legacy).
    /// </summary>
    public static Teacher? GetMainTeacher(this Schedule schedule, Lesson lesson)
    {
        if (lesson.CourseSectionId != 0)
        {
            var section = schedule.GetCourseSection(lesson);
            if (section is not null)
            {
                // Với co-teaching: lấy GV đầu tiên role=Main
                // (schedule không biết tuần nào → dùng GV 1 để check slot)
                var mainTeacherId = section.SectionTeachers
                    .Where(static st => st.Role == Enums.TeacherRole.Main)
                    .Select(static st => st.TeacherId)
                    .FirstOrDefault();

                if (mainTeacherId != 0)
                    return schedule.Teachers.FirstOrDefault(t => t.Id == mainTeacherId);
            }
        }

        // Legacy fallback
        return schedule.Teachers.FirstOrDefault(t => t.Id == lesson.TeacherId);
    }

    /// <summary>
    /// Lấy TẤT CẢ Teachers của Lesson (bao gồm co-teaching).
    /// Dùng cho H14: tất cả SectionTeachers phải available cùng slot.
    /// </summary>
    public static IReadOnlyList<Teacher> GetAllTeachers(this Schedule schedule, Lesson lesson)
    {
        if (lesson.CourseSectionId != 0)
        {
            var section = schedule.GetCourseSection(lesson);
            if (section is not null && section.SectionTeachers.Count > 0)
            {
                var teacherIds = section.SectionTeachers.Select(static st => st.TeacherId).ToHashSet();
                var teachers = schedule.Teachers.Where(t => teacherIds.Contains(t.Id)).ToList();
                if (teachers.Count > 0) return teachers;
            }
        }

        // Legacy fallback
        var fallback = schedule.Teachers.FirstOrDefault(t => t.Id == lesson.TeacherId);
        return fallback is null ? [] : [fallback];
    }

    /// <summary>
    /// Lấy tất cả StudentGroups của Lesson.
    /// Dùng cho H3 (no-split SV) và H9 (elective no-conflict).
    /// </summary>
    public static IReadOnlyList<StudentGroup> GetStudentGroups(this Schedule schedule, Lesson lesson)
    {
        if (lesson.CourseSectionId != 0)
        {
            var section = schedule.GetCourseSection(lesson);
            if (section is not null && section.StudentGroups.Count > 0)
                return [.. section.StudentGroups];
        }

        // Legacy fallback
        var fallback = schedule.StudentGroups.FirstOrDefault(g => g.Id == lesson.StudentGroupId);
        return fallback is null ? [] : [fallback];
    }

    /// <summary>
    /// Lấy CourseSection của Lesson.
    /// </summary>
    public static CourseSection? GetCourseSection(this Schedule schedule, Lesson lesson)
    {
        if (lesson.CourseSectionId == 0) return null;
        return schedule.CourseSections.FirstOrDefault(cs => cs.Id == lesson.CourseSectionId);
    }

    /// <summary>
    /// Lấy Course của Lesson (qua CourseSection hoặc Subject legacy).
    /// </summary>
    public static Course? GetCourse(this Schedule schedule, Lesson lesson)
    {
        var section = schedule.GetCourseSection(lesson);
        if (section is not null)
            return schedule.Courses.FirstOrDefault(c => c.Id == section.CourseId);

        // Không có Course tương ứng cho legacy Subjects
        return null;
    }

    /// <summary>
    /// Lấy TimeSlot của Lesson.
    /// </summary>
    public static TimeSlot? GetTimeSlot(this Schedule schedule, Lesson lesson)
    {
        if (!lesson.TimeSlotId.HasValue) return null;
        return schedule.TimeSlots.FirstOrDefault(ts => ts.Id == lesson.TimeSlotId.Value);
    }

    /// <summary>
    /// Lấy Room của Lesson.
    /// </summary>
    public static Room? GetRoom(this Schedule schedule, Lesson lesson)
    {
        if (!lesson.RoomId.HasValue) return null;
        return schedule.Rooms.FirstOrDefault(r => r.Id == lesson.RoomId.Value);
    }

    /// <summary>
    /// Check xem TimeSlot có nằm trong Lunch Break không.
    /// Với khung giờ mới: nghỉ trưa 12:30–13:00 (giữa Tiết 6 kết thúc 12:30 và Tiết 7 bắt đầu 13:00).
    /// Không có slot nào nằm trong khoảng này, nhưng hàm giữ lại để tránh xếp slot overlap.
    /// </summary>
    public static bool IsLunchBreak(TimeSlot slot)
    {
        var lunchStart = new TimeOnly(12, 30);
        var lunchEnd   = new TimeOnly(13, 0);
        // Slot overlap với khoảng nghỉ nếu: StartTime < 13:00 VÀ EndTime > 12:30
        return slot.StartTime < lunchEnd && slot.EndTime > lunchStart;
    }

    /// <summary>
    /// Check xem TimeSlot có thuộc ca sáng không.
    /// Ca sáng: bắt đầu trước 12:30 (Tiết 1–6: 07:00–12:30).
    /// Ca chiều: bắt đầu từ 13:00 trở đi (Tiết 7–12).
    /// </summary>
    public static bool IsMorningSlot(TimeSlot slot)
        => slot.StartTime < new TimeOnly(12, 30);

    /// <summary>
    /// Giờ kết thúc tối đa cho phép (20:00 = 8 PM).
    /// </summary>
    private static readonly TimeOnly MaxEndTime = new(20, 0);

    /// <summary>
    /// Trả về tất cả TimeSlot IDs mà lesson chiếm đóng.
    /// Lesson ở slot T với duration D chiếm [T, T+1, ..., T+D-1] (cùng ngày, liên tiếp).
    /// </summary>
    public static IReadOnlyList<int> GetOccupiedSlotIds(
        Lesson lesson,
        IReadOnlyDictionary<int, TimeSlot> slotById,
        IReadOnlyList<TimeSlot> sortedSlotsPerDay)
    {
        if (!lesson.TimeSlotId.HasValue) return [];
        if (!slotById.TryGetValue(lesson.TimeSlotId.Value, out var startSlot)) return [lesson.TimeSlotId.Value];

        var duration = lesson.SessionDuration;
        if (duration <= 1) return [lesson.TimeSlotId.Value];

        var result = new List<int>(duration) { startSlot.Id };
        var day = startSlot.DayOfWeek;

        // Tìm các slot liên tiếp cùng ngày, sắp theo StartTime
        var sameDay = sortedSlotsPerDay
            .Where(ts => ts.DayOfWeek == day && !IsLunchBreak(ts))
            .OrderBy(ts => ts.StartTime)
            .ToList();

        var idx = sameDay.FindIndex(ts => ts.Id == startSlot.Id);
        for (var i = 1; i < duration && idx + i < sameDay.Count; i++)
            result.Add(sameDay[idx + i].Id);

        return result;
    }

    /// <summary>
    /// Kiểm tra xem một slot có hợp lệ để đặt lesson với duration D không.
    /// Rules:
    ///   1. Không được xếp vào giờ nghỉ trưa.
    ///   2. Nếu bắt đầu ca sáng → phải kết thúc trong ca sáng (không vượt 12:00).
    ///   3. Không được kết thúc sau 20:00 (tối đa 8 PM).
    ///   4. Cần đủ D tiết liên tiếp cùng ngày.
    /// </summary>
    public static bool CanFitDuration(
        TimeSlot startSlot,
        int duration,
        IReadOnlyList<TimeSlot> allSortedSlots)
    {
        if (IsLunchBreak(startSlot)) return false;
        if (duration <= 1)
        {
            // Slot đơn: chỉ cần check không vượt 20:00
            return startSlot.EndTime <= MaxEndTime;
        }

        var day = startSlot.DayOfWeek;
        var isMorning = IsMorningSlot(startSlot);

        // Lọc slot cùng ngày, không phải giờ trưa
        // Nếu bắt đầu ca sáng → chỉ dùng slot sáng (trước 12:00)
        // Nếu bắt đầu ca chiều → chỉ dùng slot chiều (từ 13:00 trở đi)
        var sameSession = allSortedSlots
            .Where(ts =>
                ts.DayOfWeek == day
                && !IsLunchBreak(ts)
                && (isMorning ? IsMorningSlot(ts) : !IsMorningSlot(ts)))
            .OrderBy(ts => ts.StartTime)
            .ToList();

        var idx = sameSession.FindIndex(ts => ts.Id == startSlot.Id);
        if (idx < 0) return false;

        // Phải có đủ D slot liên tiếp trong cùng session
        if (idx + duration > sameSession.Count) return false;

        // Slot cuối cùng trong span này không được kết thúc sau 20:00
        var lastSlot = sameSession[idx + duration - 1];
        if (lastSlot.EndTime > MaxEndTime) return false;

        return true;
    }
}
