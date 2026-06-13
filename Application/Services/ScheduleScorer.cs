using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Domain.Common;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;
using SortSchedule.Domain.Extensions;

namespace SortSchedule.Application.Services;

public sealed class ScheduleScorer : IScheduleScorer
{
    public HardSoftScore CalculateScore(Schedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        var hard = 0;
        var soft = 0;

        var roomById = schedule.Rooms.ToDictionary(static r => r.Id);
        var slotById = schedule.TimeSlots.ToDictionary(static ts => ts.Id);
        var sortedSlots = schedule.TimeSlots
            .Where(static ts => !ScheduleExtensions.IsLunchBreak(ts))
            .OrderBy(static ts => ts.DayOfWeek).ThenBy(static ts => ts.StartTime)
            .ToList();
        var lessonsWithSlot = schedule.Lessons.Where(static l => l.TimeSlotId.HasValue).ToArray();

        // Pre-expand: for each lesson, compute all slot IDs it occupies (start + duration-1 consecutive)
        var occupiedByLesson = lessonsWithSlot.ToDictionary(
            static l => l.Id,
            l => ScheduleExtensions.GetOccupiedSlotIds(l, slotById, sortedSlots));
        // ── Hard Constraints ──────────────────────────────────────────
        ScoreH1_NoSplitTeacher(schedule, lessonsWithSlot, occupiedByLesson, ref hard);
        ScoreH2_NoSplitRoom(lessonsWithSlot, occupiedByLesson, ref hard);
        ScoreH3_NoSplitStudentGroup(schedule, lessonsWithSlot, occupiedByLesson, ref hard);
        ScoreH4_TeacherAvailableWindow(schedule, lessonsWithSlot, slotById, sortedSlots, ref hard);
        ScoreH6_RoomCapacity(schedule, roomById, ref hard);
        ScoreH7_RoomType(schedule, roomById, ref hard);
        ScoreH8_MultiSessionNoSameDay(schedule, slotById, ref hard);
        ScoreH9_ElectiveNoConflict(schedule, lessonsWithSlot, slotById, ref hard);
        ScoreH10_RequiredFullyPlaced(schedule, ref hard);
        ScoreH11_MaxSlotsPerWeek(schedule, ref hard);
        ScoreH12_LunchBreak(lessonsWithSlot, slotById, ref hard);
        ScoreH13_RequiredSingleSectionNoOverlap(schedule, lessonsWithSlot, ref hard);
        ScoreH14_CoteachingAvailability(schedule, lessonsWithSlot, slotById, ref hard);

        // ── Soft Constraints ──────────────────────────────────────────
        ScoreS1_StudentSpread(schedule, lessonsWithSlot, slotById, ref soft);
        ScoreS2_MaxLessonsPerDayStudent(schedule, lessonsWithSlot, slotById, ref soft);
        ScoreS3_GomNgayGVMoi(schedule, lessonsWithSlot, slotById, ref soft);
        ScoreS4_LecturerConstraintPreference(schedule, lessonsWithSlot, ref soft);
        ScoreS5_MultiSessionGap(schedule, lessonsWithSlot, slotById, ref soft);
        ScoreS6_TeacherOutsideWindow(schedule, lessonsWithSlot, slotById, ref soft);
        ScoreS7_StudentIdleGap(schedule, lessonsWithSlot, slotById, ref soft);
        ScoreS8_SaturdayAvoidance(lessonsWithSlot, slotById, ref soft);
        ScoreS9_SameTeacherSameDay(schedule, lessonsWithSlot, slotById, ref soft);
        ScoreS10_AvoidLateDay(lessonsWithSlot, slotById, ref soft);
        ScoreS11_TeacherIdleGap(schedule, lessonsWithSlot, slotById, ref soft);

        return new HardSoftScore(hard, soft);
    }

    /// <summary>
    /// Trả về điểm chi tiết từng hard constraint — dùng để debug.
    /// Key = tên constraint, Value = điểm âm (0 = không vi phạm).
    /// </summary>
    public Dictionary<string, int> CalculateScoreDetailed(Schedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        var roomById = schedule.Rooms.ToDictionary(static r => r.Id);
        var slotById = schedule.TimeSlots.ToDictionary(static ts => ts.Id);
        var sortedSlots = schedule.TimeSlots
            .Where(static ts => !ScheduleExtensions.IsLunchBreak(ts))
            .OrderBy(static ts => ts.DayOfWeek).ThenBy(static ts => ts.StartTime)
            .ToList();
        var lessonsWithSlot = schedule.Lessons.Where(static l => l.TimeSlotId.HasValue).ToArray();
        var occupiedByLesson = lessonsWithSlot.ToDictionary(
            static l => l.Id,
            l => ScheduleExtensions.GetOccupiedSlotIds(l, slotById, sortedSlots));

        var result = new Dictionary<string, int>();
        int h;

        h = 0; ScoreH1_NoSplitTeacher(schedule, lessonsWithSlot, occupiedByLesson, ref h); result["H1_NoSplitTeacher"] = h;
        h = 0; ScoreH2_NoSplitRoom(lessonsWithSlot, occupiedByLesson, ref h); result["H2_NoSplitRoom"] = h;
        h = 0; ScoreH3_NoSplitStudentGroup(schedule, lessonsWithSlot, occupiedByLesson, ref h); result["H3_NoSplitGroup"] = h;
        h = 0; ScoreH4_TeacherAvailableWindow(schedule, lessonsWithSlot, slotById, sortedSlots, ref h); result["H4_TeacherWindow"] = h;
        h = 0; ScoreH6_RoomCapacity(schedule, roomById, ref h); result["H6_RoomCapacity"] = h;
        h = 0; ScoreH7_RoomType(schedule, roomById, ref h); result["H7_RoomType"] = h;
        h = 0; ScoreH8_MultiSessionNoSameDay(schedule, slotById, ref h); result["H8_MultiSessionDay"] = h;
        h = 0; ScoreH9_ElectiveNoConflict(schedule, lessonsWithSlot, slotById, ref h); result["H9_ElectiveConflict"] = h;
        h = 0; ScoreH10_RequiredFullyPlaced(schedule, ref h); result["H10_RequiredPlaced"] = h;
        h = 0; ScoreH11_MaxSlotsPerWeek(schedule, ref h); result["H11_MaxSlots"] = h;
        h = 0; ScoreH12_LunchBreak(lessonsWithSlot, slotById, ref h); result["H12_LunchBreak"] = h;
        h = 0; ScoreH13_RequiredSingleSectionNoOverlap(schedule, lessonsWithSlot, ref h); result["H13_SingleSectionOverlap"] = h;
        h = 0; ScoreH14_CoteachingAvailability(schedule, lessonsWithSlot, slotById, ref h); result["H14_CoteachingAvail"] = h;

        return result;
    }

    // ─── Hard Constraints ────────────────────────────────────────────

    private static void ScoreH1_NoSplitTeacher(
        Schedule schedule, Lesson[] lessons,
        IReadOnlyDictionary<int, IReadOnlyList<int>> occupiedByLesson,
        ref int hard)
    {
        // Build: (teacherId, slotId) → count  [expanding all occupied slots per lesson]
        var map = new Dictionary<(int teacherId, int slotId), int>();
        foreach (var lesson in lessons)
        {
            var teachers = schedule.GetAllTeachers(lesson);
            var slots = occupiedByLesson[lesson.Id];
            foreach (var t in teachers)
                foreach (var sid in slots)
                {
                    var key = (t.Id, sid);
                    map[key] = map.GetValueOrDefault(key) + 1;
                }
        }
        foreach (var count in map.Values)
            if (count > 1) hard -= 10000 * (count - 1);
    }

    private static void ScoreH2_NoSplitRoom(
        Lesson[] lessons,
        IReadOnlyDictionary<int, IReadOnlyList<int>> occupiedByLesson,
        ref int hard)
    {
        var map = new Dictionary<(int roomId, int slotId), int>();
        foreach (var lesson in lessons.Where(static l => l.RoomId.HasValue && l.DeliveryMode != DeliveryMode.Online))
        {
            var slots = occupiedByLesson[lesson.Id];
            foreach (var sid in slots)
            {
                var key = (lesson.RoomId!.Value, sid);
                map[key] = map.GetValueOrDefault(key) + 1;
            }
        }
        foreach (var count in map.Values)
            if (count > 1) hard -= 10000 * (count - 1);
    }

    private static void ScoreH3_NoSplitStudentGroup(
        Schedule schedule, Lesson[] lessons,
        IReadOnlyDictionary<int, IReadOnlyList<int>> occupiedByLesson,
        ref int hard)
    {
        var map = new Dictionary<(int groupId, int slotId), int>();
        foreach (var lesson in lessons)
        {
            var groups = schedule.GetStudentGroups(lesson);
            var slots = occupiedByLesson[lesson.Id];
            foreach (var g in groups)
                foreach (var sid in slots)
                {
                    var key = (g.Id, sid);
                    map[key] = map.GetValueOrDefault(key) + 1;
                }
        }
        foreach (var count in map.Values)
            if (count > 1) hard -= 10000 * (count - 1);
    }

    private static void ScoreH4_TeacherAvailableWindow(
        Schedule schedule,
        Lesson[] lessons,
        Dictionary<int, TimeSlot> slotById,
        IReadOnlyList<TimeSlot> sortedSlots,
        ref int hard)
    {
        // Build teacher availability lookup without constraining by teacher type.
        var windowsByTeacher = new Dictionary<int, List<AvailableWindow>>();
        foreach (var w in schedule.AvailableWindows)
        {
            if (w.EntityType != AvailableWindowEntityType.Teacher) continue;
            if (!windowsByTeacher.TryGetValue(w.EntityId, out var list))
                windowsByTeacher[w.EntityId] = list = [];
            list.Add(w);
        }

        foreach (var lesson in lessons)
        {
            var occupiedSlotIds = ScheduleExtensions.GetOccupiedSlotIds(lesson, slotById, sortedSlots);

            var teachers = schedule.GetAllTeachers(lesson);
            foreach (var teacher in teachers)
            {
                if (!windowsByTeacher.TryGetValue(teacher.Id, out var windows)) continue;

                foreach (var slotId in occupiedSlotIds)
                {
                    if (!slotById.TryGetValue(slotId, out var slot)) continue;

                    var inWindow = windows.Any(w =>
                        w.DayOfWeek == slot.DayOfWeek &&
                        w.StartTime <= slot.StartTime.ToTimeSpan() &&
                        w.EndTime >= slot.EndTime.ToTimeSpan());
                    if (!inWindow) hard -= 10000;
                }
            }
        }
    }

    private static void ScoreH6_RoomCapacity(Schedule schedule, Dictionary<int, Room> roomById, ref int hard)
    {
        foreach (var lesson in schedule.Lessons.Where(static l => l.RoomId.HasValue && l.DeliveryMode != DeliveryMode.Online))
        {
            if (!roomById.TryGetValue(lesson.RoomId!.Value, out var room)) continue;
            var totalStudents = schedule.GetStudentGroups(lesson).Sum(static g => g.Size);
            if (totalStudents > 0 && room.Capacity < totalStudents)
                hard -= 5000;
        }
    }

    private static void ScoreH7_RoomType(Schedule schedule, Dictionary<int, Room> roomById, ref int hard)
    {
        foreach (var lesson in schedule.Lessons.Where(static l => l.RoomId.HasValue && l.DeliveryMode != DeliveryMode.Online))
        {
            var course = schedule.GetCourse(lesson);
            RoomType? required;
            if (course is not null)
                required = course.RequiredRoomType;
            else if (lesson.CourseSectionId == 0)
                required = lesson.RequiredRoomType; // legacy: always use lesson's field directly
            else
                required = null;

            if (required is null) continue;
            if (!roomById.TryGetValue(lesson.RoomId!.Value, out var room)) { hard -= 5000; continue; }
            if (room.RoomType != required.Value) hard -= 5000;
        }
    }

    private static void ScoreH8_MultiSessionNoSameDay(Schedule schedule, Dictionary<int, TimeSlot> slotById, ref int hard)
    {
        // foreach instead of GroupBy
        var sectionDays = new Dictionary<int, List<int>>();
        foreach (var lesson in schedule.Lessons)
        {
            if (lesson.CourseSectionId == 0 || !lesson.TimeSlotId.HasValue) continue;
            if (!slotById.TryGetValue(lesson.TimeSlotId.Value, out var ts)) continue;
            if (!sectionDays.TryGetValue(lesson.CourseSectionId, out var days))
                sectionDays[lesson.CourseSectionId] = days = [];
            days.Add((int)ts.DayOfWeek);
        }

        foreach (var (_, days) in sectionDays)
        {
            var seen = new HashSet<int>(days.Count);
            foreach (var day in days)
                if (!seen.Add(day)) hard -= 8000;
        }
    }

    private static void ScoreH9_ElectiveNoConflict(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int hard)
    {
        // Build elective sections list — foreach instead of LINQ
        var electiveSections = new List<CourseSection>();
        var courseById = new Dictionary<int, Course>(schedule.Courses.Count);
        foreach (var c in schedule.Courses) courseById[c.Id] = c;

        foreach (var cs in schedule.CourseSections)
        {
            if (courseById.TryGetValue(cs.CourseId, out var course) && course.CourseType == CourseType.Elective)
                electiveSections.Add(cs);
        }
        if (electiveSections.Count < 2) return;

        // lessons per section — foreach
        var lessonsBySection = new Dictionary<int, List<Lesson>>();
        foreach (var l in lessons)
        {
            if (l.CourseSectionId == 0) continue;
            if (!lessonsBySection.TryGetValue(l.CourseSectionId, out var lst))
                lessonsBySection[l.CourseSectionId] = lst = [];
            lst.Add(l);
        }

        for (var i = 0; i < electiveSections.Count; i++)
        {
            for (var j = i + 1; j < electiveSections.Count; j++)
            {
                var secA = electiveSections[i];
                var secB = electiveSections[j];

                // Check shared Major and Year without LINQ
                var groupsA = new HashSet<(int MajorId, int? Year)>(secA.StudentGroups.Count);
                foreach (var sg in secA.StudentGroups) groupsA.Add((sg.MajorId, sg.Year));
                var shared = false;
                foreach (var sg in secB.StudentGroups)
                    if (groupsA.Contains((sg.MajorId, sg.Year))) { shared = true; break; }
                if (!shared) continue;

                if (!lessonsBySection.TryGetValue(secA.Id, out var lessonsA)) continue;
                if (!lessonsBySection.TryGetValue(secB.Id, out var lessonsB)) continue;

                foreach (var la in lessonsA)
                    foreach (var lb in lessonsB)
                        if (la.TimeSlotId == lb.TimeSlotId) hard -= 5000;
            }
        }
    }

    private static void ScoreH10_RequiredFullyPlaced(Schedule schedule, ref int hard)
    {
        // Each CourseSection must have sessions equal to course.SessionsPerWeek
        foreach (var section in schedule.CourseSections)
        {
            var course = schedule.Courses.FirstOrDefault(c => c.Id == section.CourseId);
            if (course is null) continue;

            var placed = schedule.Lessons
                .Count(l => l.CourseSectionId == section.Id && l.TimeSlotId.HasValue);

            if (placed < course.SessionsPerWeek)
                hard -= 10000 * (course.SessionsPerWeek - placed);
        }
    }

    private static void ScoreH11_MaxSlotsPerWeek(Schedule schedule, ref int hard)
    {
        // foreach instead of SelectMany+GroupBy
        var countByTeacher = new Dictionary<int, int>();
        foreach (var lesson in schedule.Lessons)
        {
            if (!lesson.TimeSlotId.HasValue) continue;
            var teachers = schedule.GetAllTeachers(lesson);
            foreach (var t in teachers)
                countByTeacher[t.Id] = countByTeacher.GetValueOrDefault(t.Id) + 1;
        }

        foreach (var teacher in schedule.Teachers)
        {
            if (!countByTeacher.TryGetValue(teacher.Id, out var count)) continue;
            if (count > teacher.MaxSlotsPerWeek)
                hard -= 5000 * (count - teacher.MaxSlotsPerWeek);
        }
    }

    private static void ScoreH12_LunchBreak(Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int hard)
    {
        foreach (var lesson in lessons)
        {
            if (!slotById.TryGetValue(lesson.TimeSlotId!.Value, out var startSlot)) continue;

            // 1. Lesson starts in lunch break
            if (ScheduleExtensions.IsLunchBreak(startSlot)) { hard -= 10000; continue; }

            // 2. Multi-period lesson crosses lunch break or end of day:
            if (lesson.SessionDuration > 1)
            {
                var day = startSlot.DayOfWeek;
                var isMorning = ScheduleExtensions.IsMorningSlot(startSlot);

                // Lấy danh sách các slot trong cùng 1 buổi (sáng hoặc chiều)
                var sessionSlots = slotById.Values
                    .Where(ts => ts.DayOfWeek == day && !ScheduleExtensions.IsLunchBreak(ts) && ScheduleExtensions.IsMorningSlot(ts) == isMorning)
                    .OrderBy(static ts => ts.StartTime)
                    .ToList();

                var idx = sessionSlots.FindIndex(ts => ts.Id == startSlot.Id);
                if (idx >= 0 && idx + lesson.SessionDuration > sessionSlots.Count)
                    hard -= 10000; // not enough slots in the current session (morning/afternoon)
            }
        }
    }

    private static void ScoreH13_RequiredSingleSectionNoOverlap(Schedule schedule, Lesson[] lessons, ref int hard)
    {
        // Required courses with exactly 1 section: lessons across DIFFERENT sections of required courses must not share a slot
        var requiredCourseIds = schedule.Courses
            .Where(static c => c.CourseType == CourseType.Required)
            .Select(static c => c.Id)
            .ToHashSet();

        var singleSectionCourseIds = schedule.CourseSections
            .GroupBy(static cs => cs.CourseId)
            .Where(g => requiredCourseIds.Contains(g.Key) && g.Count() == 1)
            .Select(static g => g.Key)
            .ToHashSet();

        var relevantLessons = lessons
            .Where(l =>
            {
                var cs = schedule.CourseSections.FirstOrDefault(s => s.Id == l.CourseSectionId);
                return cs is not null && singleSectionCourseIds.Contains(cs.CourseId);
            })
            .ToList();

        var slotGroups = relevantLessons.GroupBy(static l => l.TimeSlotId!.Value);
        foreach (var g in slotGroups)
        {
            var count = g.Count();
            if (count > 1) hard -= 10000 * (count - 1);
        }
    }

    private static void ScoreH14_CoteachingAvailability(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int hard)
    {
        // Covered by H4_TeacherAvailableWindow, which checks every teacher for the full lesson duration.
    }

    // ─── Soft Constraints ────────────────────────────────────────────

    private static void ScoreS1_StudentSpread(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int soft)
    {
        // Gini-like: penalize uneven distribution of lessons per day per StudentGroup
        var groupDays = lessons
            .SelectMany(l => schedule.GetStudentGroups(l).Select(g => (GroupId: g.Id, Day: slotById.GetValueOrDefault(l.TimeSlotId!.Value)?.DayOfWeek)))
            .Where(static x => x.Day.HasValue)
            .GroupBy(static x => x.GroupId);

        foreach (var group in groupDays)
        {
            var countsByDay = group.GroupBy(static x => x.Day!.Value).Select(g => g.Count()).ToArray();
            if (countsByDay.Length < 2) continue;
            var avg = countsByDay.Average();
            var variance = countsByDay.Sum(c => Math.Abs(c - avg));
            soft -= (int)(variance * 30);
        }
    }

    private static void ScoreS2_MaxLessonsPerDayStudent(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int soft)
    {
        var groupDayCounts = lessons
            .SelectMany(l => schedule.GetStudentGroups(l)
                .Select(g => (GroupId: g.Id, Day: slotById.GetValueOrDefault(l.TimeSlotId!.Value)?.DayOfWeek)))
            .Where(static x => x.Day.HasValue)
            .GroupBy(static x => (x.GroupId, x.Day!.Value))
            .Select(static g => g.Count());

        foreach (var count in groupDayCounts)
            if (count > 4) soft -= 40 * (count - 4);
    }

    private static void ScoreS3_GomNgayGVMoi(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int soft)
    {
        // Guest teachers: penalize teaching on many different days
        var guestIds = schedule.Teachers.Where(static t => t.TeacherType == TeacherType.Guest).Select(static t => t.Id).ToHashSet();
        var teacherDays = lessons
            .SelectMany(l => schedule.GetAllTeachers(l)
                .Where(t => guestIds.Contains(t.Id))
                .Select(t => (TeacherId: t.Id, Day: slotById.GetValueOrDefault(l.TimeSlotId!.Value)?.DayOfWeek)))
            .Where(static x => x.Day.HasValue)
            .GroupBy(static x => x.TeacherId);

        foreach (var g in teacherDays)
        {
            var distinctDays = g.Select(static x => x.Day!.Value).Distinct().Count();
            if (distinctDays > 1) soft -= 50 * (distinctDays - 1);
        }
    }

    private static void ScoreS4_LecturerConstraintPreference(Schedule schedule, Lesson[] lessons, ref int soft)
    {
        var constraintsByTeacher = schedule.LecturerConstraints
            .GroupBy(static c => c.TeacherId)
            .ToDictionary(static g => g.Key, static g => g.ToDictionary(static c => c.TimeSlotId));

        foreach (var lesson in lessons)
        {
            foreach (var teacher in schedule.GetAllTeachers(lesson))
            {
                if (!constraintsByTeacher.TryGetValue(teacher.Id, out var constraints)) continue;
                if (!constraints.TryGetValue(lesson.TimeSlotId!.Value, out var c)) continue;
                if (c.IsPreferred) soft += c.Weight;
                else soft -= c.Weight;
            }
        }
    }

    private static void ScoreS5_MultiSessionGap(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int soft)
    {
        // Sessions in same CourseSection should be spread ≥ 2 days apart
        var bySection = lessons
            .Where(static l => l.CourseSectionId != 0)
            .GroupBy(static l => l.CourseSectionId);

        foreach (var group in bySection)
        {
            var days = group
                .Select(l => (int?)(slotById.GetValueOrDefault(l.TimeSlotId!.Value)?.DayOfWeek))
                .Where(static d => d.HasValue)
                .OrderBy(static d => d!.Value)
                .ToList();

            for (var i = 0; i < days.Count - 1; i++)
            {
                var gap = days[i + 1]!.Value - days[i]!.Value;
                if (gap < 2) soft -= 50;
            }
        }
    }

    private static void ScoreS6_TeacherOutsideWindow(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int soft)
    {
        var windowsByTeacher = schedule.AvailableWindows
            .Where(static w => w.EntityType == AvailableWindowEntityType.Teacher)
            .GroupBy(static w => w.EntityId)
            .ToDictionary(static g => g.Key, static g => g.ToList());

        foreach (var lesson in lessons)
        {
            if (!slotById.TryGetValue(lesson.TimeSlotId!.Value, out var slot)) continue;
            foreach (var teacher in schedule.GetAllTeachers(lesson))
            {
                if (!windowsByTeacher.TryGetValue(teacher.Id, out var windows)) continue;
                var inWindow = windows.Any(w => w.DayOfWeek == slot.DayOfWeek && w.StartTime <= slot.StartTime.ToTimeSpan() && w.EndTime >= slot.EndTime.ToTimeSpan());
                if (!inWindow) soft -= 1000;
            }
        }
    }

    private static void ScoreS7_StudentIdleGap(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int soft)
    {
        // Penalize idle gaps (free periods between lessons in same day for same StudentGroup)
        var byGroupDay = lessons
            .SelectMany(l => schedule.GetStudentGroups(l)
                .Select(g => (GroupId: g.Id, Lesson: l, Slot: slotById.GetValueOrDefault(l.TimeSlotId!.Value))))
            .Where(static x => x.Slot is not null)
            .GroupBy(static x => (x.GroupId, x.Slot!.DayOfWeek));

        foreach (var group in byGroupDay)
        {
            var slots = group.Select(static x => x.Slot!).OrderBy(static s => s.StartTime).ToArray();
            for (var i = 0; i < slots.Length - 1; i++)
            {
                if (slots[i].EndTime < slots[i + 1].StartTime)
                    soft -= 20; // gap penalty
            }
        }
    }

    private static void ScoreS8_SaturdayAvoidance(Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int soft)
    {
        foreach (var lesson in lessons)
        {
            if (slotById.TryGetValue(lesson.TimeSlotId!.Value, out var slot) && slot.DayOfWeek == DayOfWeek.Saturday)
                soft -= 80;
        }
    }

    private static void ScoreS9_SameTeacherSameDay(Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int soft)
    {
        // Teacher teaching multiple sections of the SAME course should be on the same day
        var byCourseTeacher = lessons
            .SelectMany(l =>
            {
                var cs = schedule.GetCourseSection(l);
                if (cs is null) return [];
                return schedule.GetAllTeachers(l)
                    .Select(t => (CourseId: cs.CourseId, TeacherId: t.Id,
                        Day: slotById.GetValueOrDefault(l.TimeSlotId!.Value)?.DayOfWeek));
            })
            .Where(static x => x.Day.HasValue)
            .GroupBy(static x => (x.CourseId, x.TeacherId));

        foreach (var group in byCourseTeacher)
        {
            var distinctDays = group.Select(static x => x.Day!.Value).Distinct().Count();
            if (distinctDays > 1) soft -= 40 * (distinctDays - 1);
        }
    }

    /// <summary>S10 — Tránh xếp lịch vào cuối ngày (sau 16:00).</summary>
    private static void ScoreS10_AvoidLateDay(Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int soft)
    {
        // Cutoff: sessions starting at or after 16:00 are considered "late"
        // 16:00 → mild penalty; 17:00+ → heavier penalty
        var lateCutoff = new TimeOnly(16, 0);
        var veryLateCutoff = new TimeOnly(17, 0);

        foreach (var lesson in lessons)
        {
            if (!slotById.TryGetValue(lesson.TimeSlotId!.Value, out var slot)) continue;

            if (slot.StartTime >= veryLateCutoff)
                soft -= 120;  // very late (17:00+) — strong discourage
            else if (slot.StartTime >= lateCutoff)
                soft -= 60;   // late (16:00–16:59) — moderate discourage
        }
    }

    /// <summary>S11 — Gom lịch của cùng một giảng viên, giảm tối đa các khoảng trống (idle gaps).
    /// Nếu GV có nhiều ca dạy trong cùng một ngày nhưng không liền nhau, phạt cho mỗi khoảng trống.</summary>
    private static void ScoreS11_TeacherIdleGap(
        Schedule schedule, Lesson[] lessons, Dictionary<int, TimeSlot> slotById, ref int soft)
    {
        // Group lessons by (teacherId, dayOfWeek)
        var byTeacherDay = lessons
            .SelectMany(l => schedule.GetAllTeachers(l)
                .Select(t =>
                {
                    if (!slotById.TryGetValue(l.TimeSlotId!.Value, out var slot)) return default;
                    return (TeacherId: t.Id, Day: slot.DayOfWeek, Lesson: l, Slot: slot);
                }))
            .Where(static x => x.Lesson != null)
            .GroupBy(static x => (x.TeacherId, x.Day));

        foreach (var group in byTeacherDay)
        {
            var items = group.OrderBy(static x => x.Slot.StartTime).ToList();
            for (var i = 0; i < items.Count - 1; i++)
            {
                // Find the actual end time of the current lesson
                var currentStartSlotId = items[i].Slot.Id;
                var currentDuration = items[i].Lesson.SessionDuration;
                var currentEndSlot = schedule.TimeSlots.FirstOrDefault(ts => ts.Id == currentStartSlotId + currentDuration - 1) ?? items[i].Slot;

                if (currentEndSlot.EndTime < items[i + 1].Slot.StartTime)
                {
                    soft -= 100; // gap penalty
                }
            }
        }
    }
}
