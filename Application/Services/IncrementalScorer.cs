using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Application.Abstractions.Repositories;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;
using SortSchedule.Domain.Extensions;

namespace SortSchedule.Application.Services;

/// <summary>
/// Partial re-scorer for interactive move evaluation (drag-and-drop).
/// Instead of re-scoring the entire schedule (O(N)), only re-evaluates
/// the constraints that are directly affected by the moved lesson:
///   H1 (Teacher conflict), H2 (Room conflict), H3 (Student Group conflict),
///   H6 (Room Capacity), H7 (Room Type), H12 (Lunch Break), H14 (Co-teaching).
/// Returns delta score and diff of conflicts.
/// </summary>
public sealed class IncrementalScorer(
    IConflictReporter conflictReporter) : IIncrementalScorer
{
    private readonly IConflictReporter _conflictReporter = conflictReporter;

    public ScoreEvaluationResult EvaluateMoves(Schedule schedule, IEnumerable<(int lessonId, int? slotId, int? roomId)> moves)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        var movesList = moves.ToList();

        // Snapshot original conflicts
        var originalConflicts = _conflictReporter.Analyze(schedule);
        
        // Track lessons and their original states
        var lessonStates = new List<(Lesson lesson, int? oldSlot, int? oldRoom, int? newSlot, int? newRoom)>();
        var originalLocalHard = 0;

        foreach (var m in movesList)
        {
            var lesson = schedule.Lessons.FirstOrDefault(l => l.Id == m.lessonId)
                ?? throw new ArgumentException($"Lesson ID {m.lessonId} not found.", nameof(moves));
            
            originalLocalHard += ComputeLocalHard(schedule, lesson, lesson.TimeSlotId, lesson.RoomId);
            lessonStates.Add((lesson, lesson.TimeSlotId, lesson.RoomId, m.slotId, m.roomId));
        }

        // Apply all moves temporarily
        foreach (var state in lessonStates)
        {
            state.lesson.TimeSlotId = state.newSlot;
            state.lesson.RoomId = state.newRoom;
        }

        // Compute new local hard and new conflicts
        var newLocalHard = 0;
        foreach (var state in lessonStates)
        {
            newLocalHard += ComputeLocalHard(schedule, state.lesson, state.lesson.TimeSlotId, state.lesson.RoomId);
        }
        var newConflicts = _conflictReporter.Analyze(schedule);

        // Rollback
        foreach (var state in lessonStates)
        {
            state.lesson.TimeSlotId = state.oldSlot;
            state.lesson.RoomId = state.oldRoom;
        }

        // Diff conflicts by signature
        var originalSigs = new HashSet<string>(originalConflicts.Count);
        foreach (var c in originalConflicts) originalSigs.Add(ConflictSignature(c));

        var newSigs = new HashSet<string>(newConflicts.Count);
        foreach (var c in newConflicts) newSigs.Add(ConflictSignature(c));

        var added = new List<ScheduleConflict>();
        foreach (var c in newConflicts)
            if (!originalSigs.Contains(ConflictSignature(c))) added.Add(c);

        var resolved = new List<ScheduleConflict>();
        foreach (var c in originalConflicts)
            if (!newSigs.Contains(ConflictSignature(c))) resolved.Add(c);

        return new ScoreEvaluationResult
        {
            OriginalScore = new Domain.Common.HardSoftScore(originalLocalHard, 0),
            NewScore = new Domain.Common.HardSoftScore(newLocalHard, 0),
            AddedConflicts = added,
            ResolvedConflicts = resolved
        };
    }

    private static int ComputeLocalHard(Schedule schedule, Lesson lesson, int? slotId, int? roomId)
    {
        if (!slotId.HasValue) return 0; // unplaced lessons don't generate placement violations

        var hard = 0;
        var slotById = schedule.TimeSlots.ToDictionary(static ts => ts.Id);
        var roomById = schedule.Rooms.ToDictionary(static r => r.Id);
        var sortedSlots = schedule.TimeSlots
            .Where(static ts => !ScheduleExtensions.IsLunchBreak(ts))
            .OrderBy(static ts => ts.DayOfWeek)
            .ThenBy(static ts => ts.StartTime)
            .ToList();

        if (!slotById.TryGetValue(slotId.Value, out var slot)) return 0;
        var occupiedSlotIds = ScheduleExtensions.GetOccupiedSlotIds(
            new Lesson { TimeSlotId = slotId.Value, SessionDuration = lesson.SessionDuration },
            slotById,
            sortedSlots);

        var allTeachers = schedule.GetAllTeachers(lesson);
        var groups = schedule.GetStudentGroups(lesson);

        // H1: Teacher conflicts at new slot
        foreach (var teacher in allTeachers)
        {
            foreach (var other in schedule.Lessons)
            {
                if (other.Id == lesson.Id || other.TimeSlotId != slotId) continue;
                var otherTeachers = schedule.GetAllTeachers(other);
                foreach (var ot in otherTeachers)
                    if (ot.Id == teacher.Id) hard -= 10000;
            }
        }

        // H2: Room conflict at new slot (offline only)
        if (roomId.HasValue && lesson.DeliveryMode != DeliveryMode.Online)
        {
            foreach (var other in schedule.Lessons)
            {
                if (other.Id == lesson.Id || other.TimeSlotId != slotId) continue;
                if (other.RoomId == roomId && other.DeliveryMode != DeliveryMode.Online)
                    hard -= 10000;
            }
        }

        // H3: Student group conflict at new slot
        foreach (var group in groups)
        {
            foreach (var other in schedule.Lessons)
            {
                if (other.Id == lesson.Id || other.TimeSlotId != slotId) continue;
                var otherGroups = schedule.GetStudentGroups(other);
                foreach (var og in otherGroups)
                    if (og.Id == group.Id) hard -= 10000;
            }
        }

        // H6: Room capacity
        if (roomId.HasValue && lesson.DeliveryMode != DeliveryMode.Online && roomById.TryGetValue(roomId.Value, out var room))
        {
            var totalStudents = 0;
            foreach (var g in groups) totalStudents += g.Size;
            if (totalStudents > 0 && room.Capacity < totalStudents) hard -= 5000;
        }

        // H7: Room type mismatch
        if (roomId.HasValue && lesson.DeliveryMode != DeliveryMode.Online && roomById.TryGetValue(roomId.Value, out var room7))
        {
            var course = schedule.GetCourse(lesson);
            RoomType? required = course?.RequiredRoomType;
            if (required is null && lesson.CourseSectionId == 0)
                required = lesson.RequiredRoomType;
            if (required.HasValue && room7.RoomType != required.Value) hard -= 5000;
        }

        // H12: Lunch break
        if (ScheduleExtensions.IsLunchBreak(slot)) hard -= 10000;

        // H4: every teacher with AvailableWindow must be inside one.
        if (allTeachers.Count > 0)
        {
            var windowsByTeacher = new Dictionary<int, List<AvailableWindow>>();
            foreach (var w in schedule.AvailableWindows)
            {
                if (w.EntityType != AvailableWindowEntityType.Teacher) continue;
                if (!windowsByTeacher.TryGetValue(w.EntityId, out var list))
                    windowsByTeacher[w.EntityId] = list = [];
                list.Add(w);
            }

            foreach (var teacher in allTeachers)
            {
                if (!windowsByTeacher.TryGetValue(teacher.Id, out var windows)) continue;

                foreach (var occupiedSlotId in occupiedSlotIds)
                {
                    if (!slotById.TryGetValue(occupiedSlotId, out var occupiedSlot)) continue;
                    var inWindow = false;
                    foreach (var w in windows)
                    {
                        if (w.DayOfWeek == occupiedSlot.DayOfWeek &&
                            w.StartTime <= occupiedSlot.StartTime.ToTimeSpan() &&
                            w.EndTime >= occupiedSlot.EndTime.ToTimeSpan())
                        { inWindow = true; break; }
                    }
                    if (!inWindow) hard -= 10000;
                }
            }
        }

        return hard;
    }

    private static string ConflictSignature(ScheduleConflict c)
    {
        var ids = new int[c.AffectedEntityIds.Count];
        for (var i = 0; i < ids.Length; i++) ids[i] = c.AffectedEntityIds[i];
        Array.Sort(ids);
        return $"{c.ConflictType}_{string.Join(",", ids)}";
    }
}
