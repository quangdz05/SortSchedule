using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;
using SortSchedule.Domain.Extensions;

namespace SortSchedule.Application.Services;

public sealed class GraphColoringSolver(IScheduleScorer scorer) : IScheduleSolver
{
    private readonly IScheduleScorer _scorer = scorer;

    public Schedule Solve(Schedule schedule, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        var solution = schedule.DeepClone();

        if (solution.Lessons.Count == 0 || solution.TimeSlots.Count == 0)
        {
            solution.Score = _scorer.CalculateScore(solution);
            return solution;
        }

        var context = BuildContext(solution);

        var conflictGraph = BuildConflictGraph(solution, context);

        DSaturSolve(solution, context, conflictGraph, cancellationToken);
        RepairFailedLessons(solution, context, conflictGraph, cancellationToken);

        solution.Score = _scorer.CalculateScore(solution);
        return solution;
    }


    private static SolverContext BuildContext(Schedule schedule)
    {
        var lessonsByTeacher = new Dictionary<int, HashSet<int>>();
        var lessonsByStudentGroup = new Dictionary<int, HashSet<int>>();
        var lessonsBySection = new Dictionary<int, HashSet<int>>();

        foreach (var lesson in schedule.Lessons)
        {
            var allTeachers = schedule.GetAllTeachers(lesson);
            foreach (var teacher in allTeachers)
            {
                if (!lessonsByTeacher.TryGetValue(teacher.Id, out var set))
                    lessonsByTeacher[teacher.Id] = set = [];
                set.Add(lesson.Id);
            }

            var allGroups = schedule.GetStudentGroups(lesson);
            foreach (var group in allGroups)
            {
                if (!lessonsByStudentGroup.TryGetValue(group.Id, out var gset))
                    lessonsByStudentGroup[group.Id] = gset = [];
                gset.Add(lesson.Id);
            }

            if (lesson.CourseSectionId != 0)
            {
                if (!lessonsBySection.TryGetValue(lesson.CourseSectionId, out var sset))
                    lessonsBySection[lesson.CourseSectionId] = sset = [];
                sset.Add(lesson.Id);
            }
        }

        var windowsByTeacher = schedule.AvailableWindows
            .Where(static w => w.EntityType == AvailableWindowEntityType.Teacher)
            .GroupBy(static w => w.EntityId)
            .ToDictionary(static g => g.Key, static g => g.ToList());

        var constraintsByTeacher = schedule.LecturerConstraints
            .GroupBy(static c => c.TeacherId)
            .ToDictionary(static g => g.Key, static g => g.ToList());

        var sortedSlots = schedule.TimeSlots
            .Where(static ts => !ScheduleExtensions.IsLunchBreak(ts))
            .OrderBy(static ts => ts.DayOfWeek)
            .ThenBy(static ts => ts.StartTime)
            .ToList();

        var sortedRooms = schedule.Rooms
            .OrderByDescending(static r => r.Capacity)
            .ToList();

        return new SolverContext(
            schedule.Lessons.ToDictionary(static l => l.Id),
            lessonsByTeacher,
            lessonsByStudentGroup,
            lessonsBySection,
            windowsByTeacher,
            constraintsByTeacher,
            sortedSlots,
            sortedRooms,
            schedule.TimeSlots.ToDictionary(static ts => ts.Id));
    }


    private static Dictionary<int, HashSet<int>> BuildConflictGraph(Schedule schedule, SolverContext ctx)
    {
        var graph = schedule.Lessons.ToDictionary(static l => l.Id, _ => new HashSet<int>());

        void AddEdge(int a, int b)
        {
            if (a == b) return;
            graph[a].Add(b);
            graph[b].Add(a);
        }

        foreach (var (_, lessonIds) in ctx.LessonsByTeacher)
            AddEdgesInGroup(lessonIds.ToList(), AddEdge);

        foreach (var (_, lessonIds) in ctx.LessonsByStudentGroup)
            AddEdgesInGroup(lessonIds.ToList(), AddEdge);

        var singleSectionRequired = schedule.Courses
            .Where(c => c.CourseType == CourseType.Required)
            .Select(c => c.Id)
            .ToHashSet();

        var lessonsByCourse = schedule.CourseSections
            .Where(cs => singleSectionRequired.Contains(cs.CourseId))
            .GroupBy(cs => cs.CourseId)
            .Where(static g => g.Count() == 1) // only 1 section = required single-section
            .ToDictionary(
                g => g.Key,
                g => g.SelectMany(cs =>
                    ctx.LessonsBySection.TryGetValue(cs.Id, out var ids) ? ids : []).ToList()
            );

        foreach (var (_, lessonIds) in lessonsByCourse)
            AddEdgesInGroup(lessonIds, AddEdge);

        return graph;
    }

    private static void AddEdgesInGroup(IList<int> ids, Action<int, int> addEdge)
    {
        for (var i = 0; i < ids.Count; i++)
            for (var j = i + 1; j < ids.Count; j++)
                addEdge(ids[i], ids[j]);
    }


    private void DSaturSolve(
        Schedule schedule,
        SolverContext ctx,
        Dictionary<int, HashSet<int>> conflictGraph,
        CancellationToken cancellationToken)
    {
        var assigned = new Dictionary<int, (int SlotId, int? RoomId)>();
        // assignedOccupied: lessonId → all slot IDs the lesson physically occupies (expanded)
        var assignedOccupied = new Dictionary<int, IReadOnlyList<int>>();

        var saturation = schedule.Lessons.ToDictionary(static l => l.Id, _ => new HashSet<int>());

        var unassigned = new SortedSet<LessonPriority>(LessonPriorityComparer.Instance);
        foreach (var lesson in schedule.Lessons)
        {
            if (lesson.IsPinned && lesson.TimeSlotId.HasValue)
            {
                assigned[lesson.Id] = (lesson.TimeSlotId.Value, lesson.RoomId);
                var pinnedOccupied = ScheduleExtensions.GetOccupiedSlotIds(lesson, ctx.SlotById, ctx.SortedSlots);
                assignedOccupied[lesson.Id] = pinnedOccupied;
                UpdateSaturation(lesson.Id, pinnedOccupied, conflictGraph, saturation);
                continue;
            }

            // ── Reset non-pinned lessons so stale seed data doesn't bypass the solver ──
            lesson.TimeSlotId = null;
            lesson.RoomId = null;
            lesson.IsAutoPlaceFailed = false;

            unassigned.Add(new LessonPriority(lesson.Id, 0, conflictGraph[lesson.Id].Count, GetLessonPriority(schedule, lesson)));
        }

        while (unassigned.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var current = unassigned.Min!;
            unassigned.Remove(current);

            var lesson = ctx.LessonsById[current.LessonId];
            var usedSlots = saturation[lesson.Id];

            var validSlots = GetValidSlots(schedule, lesson, usedSlots, assigned, assignedOccupied, ctx);

            if (validSlots.Count > 0)
            {
                var best = ScoreSlot(validSlots, lesson, schedule, ctx);
                lesson.TimeSlotId = best.SlotId;
                lesson.RoomId = best.RoomId;
                assigned[lesson.Id] = (best.SlotId, best.RoomId);

                // Expand occupied slots for this lesson and update saturation
                var occupied = ScheduleExtensions.GetOccupiedSlotIds(lesson, ctx.SlotById, ctx.SortedSlots);
                assignedOccupied[lesson.Id] = occupied;
                UpdateSaturation(lesson.Id, occupied, conflictGraph, saturation);

                var toUpdate = conflictGraph[lesson.Id]
                    .Where(nId => !assigned.ContainsKey(nId))
                    .ToList();

                foreach (var nId in toUpdate)
                {
                    var n = ctx.LessonsById[nId];
                    var oldPriority = unassigned.FirstOrDefault(p => p.LessonId == nId);
                    if (oldPriority is not null)
                    {
                        unassigned.Remove(oldPriority);
                        unassigned.Add(new LessonPriority(
                            nId,
                            saturation[nId].Count,
                            conflictGraph[nId].Count,
                            GetLessonPriority(schedule, n)));
                    }
                }
            }
            else
            {
                // Không tìm được slot hợp lệ → đánh flag để người dùng xếp tay
                lesson.TimeSlotId = null;
                lesson.RoomId = null;
                lesson.IsAutoPlaceFailed = true;
            }
        }
    }


    private static List<(int SlotId, int? RoomId)> GetValidSlots(
        Schedule schedule,
        Lesson lesson,
        HashSet<int> usedSlotsByNeighbors,
        Dictionary<int, (int SlotId, int? RoomId)> assigned,
        Dictionary<int, IReadOnlyList<int>> assignedOccupied,
        SolverContext ctx)
    {
        var result = new List<(int SlotId, int? RoomId)>();
        var duration = lesson.SessionDuration;

        var candidateSlots = GetCandidateTimeSlots(schedule, lesson, ctx);

        // ── BUG FIX: expand ALL occupied slots for each assigned lesson, not just the start slot ──
        // roomUsedAtSlot[sid] = set of roomIds blocked at slot sid (across all occupied slots of each lesson)
        var roomUsedAtSlot = new Dictionary<int, HashSet<int>>();
        foreach (var (lessonId, (_, roomId)) in assigned)
        {
            if (!roomId.HasValue) continue;
            if (!assignedOccupied.TryGetValue(lessonId, out var occ)) continue;
            foreach (var sid in occ)
            {
                if (!roomUsedAtSlot.TryGetValue(sid, out var rs)) roomUsedAtSlot[sid] = rs = [];
                rs.Add(roomId.Value);
            }
        }

        foreach (var slot in candidateSlots)
        {
            if (ScheduleExtensions.IsLunchBreak(slot)) continue;

            if (!ScheduleExtensions.CanFitDuration(slot, duration, ctx.SortedSlots)) continue;

            var occupiedIds = ScheduleExtensions.GetOccupiedSlotIds(
                new Lesson { TimeSlotId = slot.Id, SessionDuration = duration },
                ctx.SlotById,
                ctx.SortedSlots);

            if (!AllTeachersFitAvailability(schedule, lesson, occupiedIds, ctx)) continue;

            // A slot is only valid if NONE of its occupied IDs conflict with neighbors
            if (occupiedIds.Any(usedSlotsByNeighbors.Contains)) continue;

            var crs = schedule.GetCourse(lesson);
            if (crs?.DeliveryMode == DeliveryMode.Online)
            {
                result.Add((slot.Id, null));
                continue;
            }

            var totalStudents = schedule.GetStudentGroups(lesson).Sum(static g => g.Size);
            var course = schedule.GetCourse(lesson);
            var requiredType = course?.RequiredRoomType;
            if (requiredType is null && lesson.CourseSectionId == 0)
                requiredType = lesson.RequiredRoomType == default ? null : (RoomType?)lesson.RequiredRoomType;

            foreach (var room in ctx.SortedRooms)
            {
                if (requiredType.HasValue && room.RoomType != requiredType.Value) continue;
                if (totalStudents > 0 && room.Capacity < totalStudents) continue;

                // ── BUG FIX: check ALL occupied slots, not just start slot ──
                var roomFree = occupiedIds.All(sid =>
                    !roomUsedAtSlot.TryGetValue(sid, out var usedRooms) || !usedRooms.Contains(room.Id));

                if (roomFree)
                {
                    result.Add((slot.Id, room.Id));
                    break;
                }
            }
        }

        return result;
    }

    private static void RepairFailedLessons(
        Schedule schedule,
        SolverContext ctx,
        Dictionary<int, HashSet<int>> conflictGraph,
        CancellationToken cancellationToken)
    {
        var assigned = schedule.Lessons
            .Where(static l => l.TimeSlotId.HasValue)
            .ToDictionary(static l => l.Id, static l => (SlotId: l.TimeSlotId!.Value, l.RoomId));

        var assignedOccupied = schedule.Lessons
            .Where(static l => l.TimeSlotId.HasValue)
            .ToDictionary(
                static l => l.Id,
                l => ScheduleExtensions.GetOccupiedSlotIds(l, ctx.SlotById, ctx.SortedSlots));

        var failedLessons = schedule.Lessons
            .Where(static l => l.IsAutoPlaceFailed || !l.TimeSlotId.HasValue)
            .OrderByDescending(l => GetLessonPriority(schedule, l))
            .ThenBy(static l => l.Id)
            .ToList();

        foreach (var lesson in failedLessons)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var usedSlotsByNeighbors = GetUsedSlotsByAssignedNeighbors(
                lesson.Id,
                conflictGraph,
                assigned,
                assignedOccupied);

            var validSlots = GetValidSlots(schedule, lesson, usedSlotsByNeighbors, assigned, assignedOccupied, ctx);
            if (validSlots.Count == 0) continue;

            var best = ScoreSlot(validSlots, lesson, schedule, ctx);
            lesson.TimeSlotId = best.SlotId;
            lesson.RoomId = best.RoomId;
            lesson.IsAutoPlaceFailed = false;

            assigned[lesson.Id] = (best.SlotId, best.RoomId);
            assignedOccupied[lesson.Id] = ScheduleExtensions.GetOccupiedSlotIds(lesson, ctx.SlotById, ctx.SortedSlots);
        }
    }

    private static HashSet<int> GetUsedSlotsByAssignedNeighbors(
        int lessonId,
        Dictionary<int, HashSet<int>> conflictGraph,
        Dictionary<int, (int SlotId, int? RoomId)> assigned,
        Dictionary<int, IReadOnlyList<int>> assignedOccupied)
    {
        var usedSlots = new HashSet<int>();
        foreach (var neighborId in conflictGraph[lessonId])
        {
            if (!assigned.ContainsKey(neighborId)) continue;
            if (!assignedOccupied.TryGetValue(neighborId, out var occupiedIds)) continue;
            foreach (var slotId in occupiedIds)
                usedSlots.Add(slotId);
        }

        return usedSlots;
    }

    private static bool AllTeachersFitAvailability(
        Schedule schedule,
        Lesson lesson,
        IReadOnlyList<int> occupiedSlotIds,
        SolverContext ctx)
    {
        foreach (var teacher in schedule.GetAllTeachers(lesson))
        {
            if (!ctx.WindowsByTeacher.TryGetValue(teacher.Id, out var windows) || windows.Count == 0)
                continue;

            foreach (var slotId in occupiedSlotIds)
            {
                if (!ctx.SlotById.TryGetValue(slotId, out var slot)) continue;
                var inWindow = windows.Any(w =>
                    w.DayOfWeek == slot.DayOfWeek &&
                    w.StartTime <= slot.StartTime.ToTimeSpan() &&
                    w.EndTime >= slot.EndTime.ToTimeSpan());

                if (!inWindow) return false;
            }
        }

        return true;
    }

    private static List<TimeSlot> GetCandidateTimeSlots(Schedule schedule, Lesson lesson, SolverContext ctx)
    {
        var allTeachers = schedule.GetAllTeachers(lesson);

        var blacklistedSlotIds = allTeachers
            .SelectMany(t => ctx.ConstraintsByTeacher.TryGetValue(t.Id, out var c) ? c : [])
            .Where(static c => !c.IsPreferred)
            .Select(static c => c.TimeSlotId)
            .ToHashSet();

        var teachersWithWindows = allTeachers
            .Select(t => (Teacher: t, Windows: ctx.WindowsByTeacher.TryGetValue(t.Id, out var windows) ? windows : []))
            .Where(static x => x.Windows.Count > 0)
            .ToList();

        return ctx.SortedSlots.Where(slot =>
            !blacklistedSlotIds.Contains(slot.Id) &&
            teachersWithWindows.All(tw =>
                tw.Windows.Any(w =>
                    w.DayOfWeek == slot.DayOfWeek &&
                    w.StartTime <= slot.StartTime.ToTimeSpan() &&
                    w.EndTime >= slot.EndTime.ToTimeSpan()))
        ).ToList();
    }


    private static (int SlotId, int? RoomId) ScoreSlot(
        List<(int SlotId, int? RoomId)> candidates,
        Lesson lesson,
        Schedule schedule,
        SolverContext ctx)
    {
        var allTeachers = schedule.GetAllTeachers(lesson);

        var preferredSlotIds = allTeachers
            .SelectMany(t => ctx.ConstraintsByTeacher.TryGetValue(t.Id, out var c) ? c : [])
            .Where(static c => c.IsPreferred)
            .Select(static c => c.TimeSlotId)
            .ToHashSet();

        var best = candidates[0];
        var bestScore = int.MinValue;

        foreach (var candidate in candidates)
        {
            if (!ctx.SlotById.TryGetValue(candidate.SlotId, out var slot)) continue;

            var score = 0;

            // ── Preferred slot bonus ──
            if (preferredSlotIds.Contains(candidate.SlotId)) score += 50;

            // ── Strongly prefer morning slots (before 12:00) ──
            if (ScheduleExtensions.IsMorningSlot(slot))
                score += 30;

            // ── Prefer earlier start time within day ──
            // StartTime ranges 07:00–19:00 → earlier = higher score
            score -= (int)(slot.StartTime.Hour * 4 + slot.StartTime.Minute / 15);

            // ── Penalize Saturday ──
            if (slot.DayOfWeek == DayOfWeek.Saturday) score -= 60;

            // ── Penalize late slots (>= 17:00: hard discourage; >= 16:00: mild) ──
            if (slot.StartTime >= new TimeOnly(17, 0)) score -= 40;
            else if (slot.StartTime >= new TimeOnly(16, 0)) score -= 20;

            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        return best;
    }


    /// <summary>
    /// BUG FIX: propagate ALL occupied slot IDs (not just start slot) into neighbor saturation sets.
    /// This prevents neighbors from being assigned to any slot that overlaps with this lesson's full duration.
    /// </summary>
    private static void UpdateSaturation(
        int lessonId,
        IReadOnlyList<int> occupiedSlotIds,
        Dictionary<int, HashSet<int>> graph,
        Dictionary<int, HashSet<int>> saturation)
    {
        foreach (var neighborId in graph[lessonId])
            foreach (var sid in occupiedSlotIds)
                saturation[neighborId].Add(sid);
    }


    private static int GetLessonPriority(Schedule schedule, Lesson lesson)
    {
        var course = schedule.GetCourse(lesson);
        var allTeachers = schedule.GetAllTeachers(lesson);
        var hasGuest = allTeachers.Any(static t => t.TeacherType == TeacherType.Guest);

        if (course is null) return 1;

        return (hasGuest, course.CourseType, course.SessionsPerWeek) switch
        {
            (true, CourseType.Required, > 1) => 5,
            (true, _, _) => 4,
            (false, CourseType.Required, > 1) => 3,
            (false, CourseType.Required, _) => 2,
            _ => 1
        };
    }


    private sealed record SolverContext(
        Dictionary<int, Lesson> LessonsById,
        Dictionary<int, HashSet<int>> LessonsByTeacher,
        Dictionary<int, HashSet<int>> LessonsByStudentGroup,
        Dictionary<int, HashSet<int>> LessonsBySection,
        Dictionary<int, List<AvailableWindow>> WindowsByTeacher,
        Dictionary<int, List<LecturerConstraint>> ConstraintsByTeacher,
        List<TimeSlot> SortedSlots,
        List<Room> SortedRooms,
        Dictionary<int, TimeSlot> SlotById);

    private sealed record LessonPriority(int LessonId, int Saturation, int Degree, int TypePriority);

    private sealed class LessonPriorityComparer : IComparer<LessonPriority>
    {
        public static readonly LessonPriorityComparer Instance = new();

        public int Compare(LessonPriority? x, LessonPriority? y)
        {
            if (x is null && y is null) return 0;
            if (x is null) return 1;
            if (y is null) return -1;

            var satCmp = y.Saturation.CompareTo(x.Saturation);
            if (satCmp != 0) return satCmp;

            var typeCmp = y.TypePriority.CompareTo(x.TypePriority);
            if (typeCmp != 0) return typeCmp;

            var degCmp = y.Degree.CompareTo(x.Degree);
            if (degCmp != 0) return degCmp;

            return x.LessonId.CompareTo(y.LessonId);
        }
    }
}
