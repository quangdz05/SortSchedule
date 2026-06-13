using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Application.Abstractions.Repositories;
using SortSchedule.Application.Entities;
using SortSchedule.Application.Options;
using SortSchedule.Domain.Common;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;
using SortSchedule.Domain.Extensions;

namespace SortSchedule.Application.Services;

public sealed class TabuSearchSolver : IScheduleSolver
{
    private readonly IScheduleScorer _scorer;
    private readonly TabuSearchOptions _options;
    private readonly Random _random;

    public TabuSearchSolver(IScheduleScorer scorer, TabuSearchOptions options)
    {
        _scorer = scorer;
        _options = options;
        _options.TabuTenure = Math.Max(1, _options.TabuTenure);
        _options.MaxIterations = Math.Max(1, _options.MaxIterations);
        _options.NeighborhoodSize = Math.Max(1, _options.NeighborhoodSize);
        _random = _options.RandomSeed.HasValue ? new Random(_options.RandomSeed.Value) : new Random();
    }

    // ─────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────

    public Schedule Solve(Schedule schedule, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        if (schedule.Lessons.Count == 0 || schedule.Rooms.Count == 0 || schedule.TimeSlots.Count == 0)
        {
            schedule.Score = _scorer.CalculateScore(schedule);
            return schedule;
        }

        // ── Flatten to arrays for O(1) random access ──────────────────
        var lessons = schedule.Lessons.ToArray();
        var rooms = schedule.Rooms.ToArray();
        var timeSlots = schedule.TimeSlots.ToArray();

        // lessonIndex: lessonId → position in lessons[]
        var lessonIndex = new Dictionary<int, int>(lessons.Length);
        for (var i = 0; i < lessons.Length; i++)
            lessonIndex[lessons[i].Id] = i;

        // Pre-allocate best state (int[n*3]: [slot, room, autoPlaceFailed]) — no per-iteration heap alloc
        var bestState = new int[lessons.Length * 3];
        SnapshotStateTo(lessons, bestState);

        var currentScore = _scorer.CalculateScore(schedule);
        var bestScore = currentScore;

        var tabuQueue = new Queue<string>(_options.TabuTenure + 10);
        var tabuSet = new HashSet<string>(_options.TabuTenure + 10, StringComparer.Ordinal);
        var stagnationCount = 0;

        for (var iteration = 0; iteration < _options.MaxIterations; iteration++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Early Stopping: Nếu đã đạt điểm HardScore = 0 (không còn lỗi vi phạm), 
            // ta chỉ cho phép nó tìm kiếm thêm tối đa 50 vòng để tối ưu Soft Score rồi dừng sớm.
            if (bestScore.HardScore == 0 && stagnationCount >= 50)
            {
                break;
            }

            // Conflict-directed: identify violating lessons for biased sampling
            var violatingIds = FindViolatingLessonIds(lessons, schedule);

            var (neighborScore, bestMove, bestMoveKey) = FindBestNeighbor(
                schedule, lessons, lessonIndex, rooms, timeSlots,
                bestScore, tabuSet, violatingIds);

            if (bestMove is null) break;

            // Commit best move permanently (mutate in place — no clone)
            CommitMove(lessons, lessonIndex, bestMove.Value);
            currentScore = neighborScore;

            if (currentScore > bestScore)
            {
                bestScore = currentScore;
                SnapshotStateTo(lessons, bestState); // O(n) int copy, not object graph clone
                stagnationCount = 0;
            }
            else
            {
                stagnationCount++;
                // Nếu HardScore chưa bằng 0, ta kiên nhẫn đợi 500 vòng
                var maxStagnation = bestScore.HardScore == 0 ? 50 : 500;
                if (stagnationCount >= maxStagnation && iteration >= _options.MinIterations) break;
            }

            tabuQueue.Enqueue(bestMoveKey!);
            tabuSet.Add(bestMoveKey!);
            if (tabuQueue.Count > _options.TabuTenure)
                tabuSet.Remove(tabuQueue.Dequeue());
        }

        // Restore best known state back into the schedule
        ApplyStateToLessons(lessons, bestState);
        schedule.Score = bestScore;
        return schedule;
    }

    // ─────────────────────────────────────────────────────────────────
    // Neighbor Evaluation — Mutate → Score → Revert (zero DeepClone)
    // ─────────────────────────────────────────────────────────────────

    private (HardSoftScore Score, ScheduleMove? Move, string? MoveKey) FindBestNeighbor(
        Schedule schedule,
        Lesson[] lessons,
        Dictionary<int, int> lessonIndex,
        Room[] rooms,
        TimeSlot[] timeSlots,
        HardSoftScore globalBest,
        HashSet<string> tabuSet,
        HashSet<int> violatingIds)
    {
        ScheduleMove? bestMove = null;
        string? bestMoveKey = null;
        var bestNeighborScore = new HardSoftScore(int.MinValue, int.MinValue);

        foreach (var move in GenerateMoves(lessons, rooms, timeSlots, violatingIds))
        {
            var moveKey = move.ToTabuKey();
            var isTabu = tabuSet.Contains(moveKey);

            // Mutate in place
            SaveAndApplyMove(lessons, lessonIndex, move, out var saved1, out var saved2);
            var score = _scorer.CalculateScore(schedule);
            // Revert immediately — no allocation
            RevertMove(lessons, lessonIndex, saved1, saved2);

            var meetsAspiration = score > globalBest;
            if (isTabu && !meetsAspiration) continue;

            if (bestMove is null || score > bestNeighborScore)
            {
                bestNeighborScore = score;
                bestMove = move;
                bestMoveKey = moveKey;
            }
        }

        return (bestNeighborScore, bestMove, bestMoveKey);
    }

    // ─────────────────────────────────────────────────────────────────
    // Conflict-Directed Move Generation
    // ─────────────────────────────────────────────────────────────────

    private IEnumerable<ScheduleMove> GenerateMoves(
        Lesson[] lessons,
        Room[] rooms,
        TimeSlot[] timeSlots,
        HashSet<int> violatingIds)
    {
        // Build candidate pools
        var movable = new List<Lesson>(lessons.Length);
        var violating = new List<Lesson>(violatingIds.Count + 1);
        var unplaced = new List<Lesson>();

        for (var i = 0; i < lessons.Length; i++)
        {
            var l = lessons[i];
            if (l.IsPinned) continue;
            movable.Add(l);
            if (violatingIds.Contains(l.Id)) violating.Add(l);
            if (!l.TimeSlotId.HasValue) unplaced.Add(l);
        }

        if (movable.Count == 0 || rooms.Length == 0 || timeSlots.Length == 0) yield break;

        // Pre-filter: exclude lunch break slots and slots outside working hours
        // This avoids wasting moves on slots the scorer will heavily penalize
        var validTimeSlots = timeSlots
            .Where(static ts => !ScheduleExtensions.IsLunchBreak(ts))
            .ToArray();
        if (validTimeSlots.Length == 0) validTimeSlots = timeSlots;

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var generated = 0;
        var attempts = 0;
        var maxAttempts = _options.NeighborhoodSize * 6;

        while (generated < _options.NeighborhoodSize && attempts < maxAttempts)
        {
            attempts++;
            var roll = _random.NextDouble();
            ScheduleMove move;

            if (unplaced.Count > 0 && roll < 0.10)
            {
                // PlaceMove: assign unplaced lesson to random valid slot+room
                var lesson = unplaced[_random.Next(unplaced.Count)];
                var slot = validTimeSlots[_random.Next(validTimeSlots.Length)];
                var roomId = lesson.DeliveryMode == DeliveryMode.Online ? null : (int?)rooms[_random.Next(rooms.Length)].Id;
                move = ScheduleMove.CreateChange(lesson.Id, roomId, slot.Id);
            }
            else if (violating.Count > 0 && roll < 0.85)
            {
                // Conflict-directed: pick a violating lesson (increased weight from 75% to 85%)
                var lesson = violating[_random.Next(violating.Count)];
                var slot = validTimeSlots[_random.Next(validTimeSlots.Length)];
                var roomId = lesson.DeliveryMode == DeliveryMode.Online ? null : (int?)rooms[_random.Next(rooms.Length)].Id;
                move = ScheduleMove.CreateChange(lesson.Id, roomId, slot.Id);
            }
            else if (movable.Count > 1 && roll < 0.93)
            {
                // Swap two random movable lessons
                var i1 = _random.Next(movable.Count);
                var i2 = _random.Next(movable.Count - 1);
                if (i2 >= i1) i2++;
                move = ScheduleMove.CreateSwap(movable[i1].Id, movable[i2].Id);
            }
            else
            {
                // Random change (exploration)
                var lesson = movable[_random.Next(movable.Count)];
                var slot = validTimeSlots[_random.Next(validTimeSlots.Length)];
                var roomId = lesson.DeliveryMode == DeliveryMode.Online ? null : (int?)rooms[_random.Next(rooms.Length)].Id;
                move = ScheduleMove.CreateChange(lesson.Id, roomId, slot.Id);
            }

            var key = move.ToTabuKey();
            if (!seen.Add(key)) continue;

            generated++;
            yield return move;
        }
    }

    // ─────────────────────────────────────────────────────────────────
    // Conflict-Directed: identify lesson IDs currently in violation
    // ─────────────────────────────────────────────────────────────────

    private static HashSet<int> FindViolatingLessonIds(Lesson[] lessons, Schedule schedule)
    {
        var violating = new HashSet<int>();

        // Pre-build slot lookup for GetOccupiedSlotIds expansion
        var slotById = schedule.TimeSlots.ToDictionary(static ts => ts.Id);
        var sortedSlots = schedule.TimeSlots
            .Where(static ts => !ScheduleExtensions.IsLunchBreak(ts))
            .OrderBy(static ts => ts.DayOfWeek).ThenBy(static ts => ts.StartTime)
            .ToList();

        // Teacher conflicts (H1) — expanded to all occupied slots
        var teacherSlotMap = new Dictionary<(int teacherId, int slotId), int>(); // → first lessonIdx
        for (var i = 0; i < lessons.Length; i++)
        {
            var l = lessons[i];
            if (!l.TimeSlotId.HasValue) continue;
            // BUG FIX: expand all occupied slots, not just start slot
            var occupied = ScheduleExtensions.GetOccupiedSlotIds(l, slotById, sortedSlots);
            var teachers = schedule.GetAllTeachers(l);
            foreach (var t in teachers)
            {
                foreach (var sid in occupied)
                {
                    var key = (t.Id, sid);
                    if (!teacherSlotMap.TryAdd(key, i))
                    {
                        violating.Add(l.Id);
                        violating.Add(lessons[teacherSlotMap[key]].Id);
                    }
                }
            }
        }

        // Room conflicts (H2) — expanded to all occupied slots
        var roomSlotMap = new Dictionary<(int roomId, int slotId), int>();
        for (var i = 0; i < lessons.Length; i++)
        {
            var l = lessons[i];
            if (l.DeliveryMode == DeliveryMode.Online) continue;
            if (!l.TimeSlotId.HasValue || !l.RoomId.HasValue) continue;
            // BUG FIX: expand all occupied slots, not just start slot
            var occupied = ScheduleExtensions.GetOccupiedSlotIds(l, slotById, sortedSlots);
            foreach (var sid in occupied)
            {
                var key = (l.RoomId.Value, sid);
                if (!roomSlotMap.TryAdd(key, i))
                {
                    violating.Add(l.Id);
                    violating.Add(lessons[roomSlotMap[key]].Id);
                }
            }
        }

        // Student group conflicts (H3) — expanded to all occupied slots
        var groupSlotMap = new Dictionary<(int groupId, int slotId), int>();
        for (var i = 0; i < lessons.Length; i++)
        {
            var l = lessons[i];
            if (!l.TimeSlotId.HasValue) continue;
            // BUG FIX: expand all occupied slots, not just start slot
            var occupied = ScheduleExtensions.GetOccupiedSlotIds(l, slotById, sortedSlots);
            var groups = schedule.GetStudentGroups(l);
            foreach (var g in groups)
            {
                foreach (var sid in occupied)
                {
                    var key = (g.Id, sid);
                    if (!groupSlotMap.TryAdd(key, i))
                    {
                        violating.Add(l.Id);
                        violating.Add(lessons[groupSlotMap[key]].Id);
                    }
                }
            }
        }

        // Unplaced lessons are always "violating" (need to be placed)
        for (var i = 0; i < lessons.Length; i++)
            if (!lessons[i].TimeSlotId.HasValue && !lessons[i].IsPinned)
                violating.Add(lessons[i].Id);

        return violating;
    }

    // ─────────────────────────────────────────────────────────────────
    // 1D State helpers — int[n*3]: [slotId, roomId, autoPlaceFailed]
    // ─────────────────────────────────────────────────────────────────

    private static void SnapshotStateTo(Lesson[] lessons, int[] state)
    {
        for (var i = 0; i < lessons.Length; i++)
        {
            state[i * 3] = lessons[i].TimeSlotId ?? 0;
            state[i * 3 + 1] = lessons[i].RoomId ?? 0;
            state[i * 3 + 2] = lessons[i].IsAutoPlaceFailed ? 1 : 0;
        }
    }

    private static void ApplyStateToLessons(Lesson[] lessons, int[] state)
    {
        for (var i = 0; i < lessons.Length; i++)
        {
            var slotVal = state[i * 3];
            var roomVal = state[i * 3 + 1];
            lessons[i].TimeSlotId = slotVal == 0 ? null : slotVal;
            lessons[i].RoomId = roomVal == 0 ? null : roomVal;
            lessons[i].IsAutoPlaceFailed = state[i * 3 + 2] == 1;
        }
    }

    // ─────────────────────────────────────────────────────────────────
    // Move application helpers — no allocation, direct mutation
    // ─────────────────────────────────────────────────────────────────

    private record struct LessonSlot(int LessonId, int? SlotId, int? RoomId);

    private static void SaveAndApplyMove(
        Lesson[] lessons,
        Dictionary<int, int> lessonIndex,
        ScheduleMove move,
        out LessonSlot saved1,
        out LessonSlot saved2)
    {
        var idx1 = lessonIndex[move.LessonId];
        saved1 = new LessonSlot(move.LessonId, lessons[idx1].TimeSlotId, lessons[idx1].RoomId);

        if (move.Kind == MoveKind.Change)
        {
            saved2 = default;
            lessons[idx1].TimeSlotId = move.TimeSlotId;
            lessons[idx1].RoomId = move.RoomId;
        }
        else // Swap
        {
            var idx2 = lessonIndex[move.OtherLessonId!.Value];
            saved2 = new LessonSlot(move.OtherLessonId.Value, lessons[idx2].TimeSlotId, lessons[idx2].RoomId);
            lessons[idx1].TimeSlotId = saved2.SlotId;
            lessons[idx1].RoomId = saved2.RoomId;
            lessons[idx2].TimeSlotId = saved1.SlotId;
            lessons[idx2].RoomId = saved1.RoomId;
        }
    }

    private static void RevertMove(
        Lesson[] lessons,
        Dictionary<int, int> lessonIndex,
        LessonSlot saved1,
        LessonSlot saved2)
    {
        var idx1 = lessonIndex[saved1.LessonId];
        lessons[idx1].TimeSlotId = saved1.SlotId;
        lessons[idx1].RoomId = saved1.RoomId;

        if (saved2.LessonId != 0) // was a Swap
        {
            var idx2 = lessonIndex[saved2.LessonId];
            lessons[idx2].TimeSlotId = saved2.SlotId;
            lessons[idx2].RoomId = saved2.RoomId;
        }
    }

    private static void CommitMove(Lesson[] lessons, Dictionary<int, int> lessonIndex, ScheduleMove move)
    {
        SaveAndApplyMove(lessons, lessonIndex, move, out _, out _);

        // Clear auto-place-failed flag when solver successfully assigns a slot
        if (move.Kind == MoveKind.Change && move.TimeSlotId.HasValue)
        {
            var idx = lessonIndex[move.LessonId];
            lessons[idx].IsAutoPlaceFailed = false;
        }
    }
}
