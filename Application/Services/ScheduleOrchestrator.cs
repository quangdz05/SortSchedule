using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Application.Abstractions.Repositories;
using SortSchedule.Application.Options;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;
using SortSchedule.Application.DTOs.Schedules;
using SortSchedule.Domain.Extensions;
using Shared.Common;
using System.Net;

namespace SortSchedule.Application.Services;

public sealed class ScheduleOrchestrator(
    GraphColoringSolver graphColoringSolver,
    TabuSearchOptions tabuOptions,
    IScheduleScorer scorer,
    IScheduleScenarioRepository scenarioRepository,
    IScheduleSessionStore sessionStore,
    IInputValidator inputValidator,
    IConflictReporter conflictReporter,
    IIncrementalScorer incrementalScorer) : IScheduleOrchestrator
{
    private readonly GraphColoringSolver _graphColoringSolver = graphColoringSolver;
    private readonly TabuSearchOptions _tabuOptions = tabuOptions;
    private readonly IScheduleScorer _scorer = scorer;
    private readonly IScheduleScenarioRepository _scenarioRepository = scenarioRepository;
    private readonly IScheduleSessionStore _sessionStore = sessionStore;
    private readonly IInputValidator _inputValidator = inputValidator;
    private readonly IConflictReporter _conflictReporter = conflictReporter;
    private readonly IIncrementalScorer _incrementalScorer = incrementalScorer;

    public Result<Schedule> Solve(Schedule schedule, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        var validation = _inputValidator.Validate(schedule);
        if (!validation.Success)
            return Result<Schedule>.FailureResult(validation.Message);

        var islandCount = Math.Max(1, _tabuOptions.IslandCount);

        if (_tabuOptions.EnableConsoleLog)
        {
            Console.WriteLine("\n=========================================================================================");
            Console.WriteLine($"[SOLVER ORCHESTRATOR] Starting Solve process. Total Islands: {islandCount}");
            Console.WriteLine("=========================================================================================");
        }

        var swOverall = _tabuOptions.EnableConsoleLog ? System.Diagnostics.Stopwatch.StartNew() : null;

        // Phase 1: Graph Coloring (DSatur) — tạo lời giải ban đầu (đơn luồng do tính chất tuần tự)
        var swGraph = _tabuOptions.EnableConsoleLog ? System.Diagnostics.Stopwatch.StartNew() : null;
        var seeded = _graphColoringSolver.Solve(schedule, cancellationToken);
        if (swGraph != null)
        {
            swGraph.Stop();
            Console.WriteLine($"[SOLVER ORCHESTRATOR] Phase 1 - GraphColoringSolver (DSatur) finished in {swGraph.ElapsedMilliseconds} ms. Seeded score: Hard={seeded.Score.HardScore}, Soft={seeded.Score.SoftScore}");
        }

        // Phase 2: Multi-Start Tabu Search (Island Model)
        Schedule solved;
        var swTabu = _tabuOptions.EnableConsoleLog ? System.Diagnostics.Stopwatch.StartNew() : null;

        if (islandCount == 1)
        {
            if (_tabuOptions.EnableConsoleLog)
            {
                Console.WriteLine("[SOLVER ORCHESTRATOR] Single-threaded execution enabled. Running single Tabu Search.");
            }
            var singleSolver = new TabuSearchSolver(_scorer, _tabuOptions);
            solved = singleSolver.Solve(seeded, cancellationToken);
        }
        else
        {
            // Mỗi island nhận một DeepClone riêng + RandomSeed khác nhau
            var baseSeed = _tabuOptions.RandomSeed ?? Environment.TickCount;
            var tasks = new Task<Schedule>[islandCount];

            for (var i = 0; i < islandCount; i++)
            {
                var islandIndex = i + 1;
                var seed = baseSeed + i;
                var clone = seeded.DeepClone();
                var islandOptions = new TabuSearchOptions
                {
                    TabuTenure       = _tabuOptions.TabuTenure,
                    MaxIterations    = _tabuOptions.MaxIterations,
                    NeighborhoodSize = _tabuOptions.NeighborhoodSize,
                    MinIterations    = _tabuOptions.MinIterations,
                    RandomSeed       = seed,          // seed khác nhau → khám phá vùng khác nhau
                    IslandCount      = 1,             // island con không đệ quy
                    EnableConsoleLog = _tabuOptions.EnableConsoleLog
                };
                var islandSolver = new TabuSearchSolver(_scorer, islandOptions);

                tasks[i] = Task.Run(() =>
                {
                    var swIsland = islandOptions.EnableConsoleLog ? System.Diagnostics.Stopwatch.StartNew() : null;
                    if (islandOptions.EnableConsoleLog)
                    {
                        Console.WriteLine($"[Island #{islandIndex}] Started with Seed={seed} on Thread #{Environment.CurrentManagedThreadId}");
                    }

                    var result = islandSolver.Solve(clone, cancellationToken);

                    if (swIsland != null)
                    {
                        swIsland.Stop();
                        Console.WriteLine($"[Island #{islandIndex}] Finished in {swIsland.ElapsedMilliseconds} ms. Result score: Hard={result.Score.HardScore}, Soft={result.Score.SoftScore} on Thread #{Environment.CurrentManagedThreadId}");
                    }
                    return result;
                }, cancellationToken);
            }

            Task.WaitAll(tasks, cancellationToken);

            // Chọn island có điểm số cao nhất làm kết quả cuối cùng
            solved = tasks
                .Select(static t => t.Result)
                .MaxBy(static s => s.Score)!;
        }

        if (swTabu != null)
        {
            swTabu.Stop();
            Console.WriteLine($"[SOLVER ORCHESTRATOR] Phase 2 - Multi-Start Tabu Search finished in {swTabu.ElapsedMilliseconds} ms.");
        }

        var finalizeResult = FinalizeResult(solved);

        if (swOverall != null)
        {
            swOverall.Stop();
            Console.WriteLine($"[SOLVER ORCHESTRATOR] Overall Solve process completed in {swOverall.ElapsedMilliseconds} ms. Best Score: Hard={solved.Score.HardScore}, Soft={solved.Score.SoftScore}");
            Console.WriteLine("=========================================================================================\n");
        }

        return finalizeResult;
    }

    private Result<Schedule> FinalizeResult(Schedule solved)
    {
        var conflicts = _conflictReporter.Analyze(solved);

        // Lấy danh sách Lesson bị conflict Hard DỰA TRÊN LOẠI CONFLICT
        // Chỉ lấy AffectedEntityIds của những conflict thực sự lưu LessonId!
        var lessonConflictTypes = new HashSet<ConflictType>
        {
            ConflictType.RoomNotAssigned,
            ConflictType.LunchBreakViolation,
            ConflictType.AutoPlaceFailed,
            ConflictType.TimezoneViolation,
            ConflictType.ElectiveConflict
        };

        var hardConflictLessonIds = conflicts
            .Where(c => c.Level == ConflictLevel.Hard && lessonConflictTypes.Contains(c.ConflictType))
            .SelectMany(c => c.AffectedEntityIds)
            .ToHashSet();

        foreach (var lesson in solved.Lessons)
        {
            if (hardConflictLessonIds.Contains(lesson.Id) || lesson.IsAutoPlaceFailed)
            {
                lesson.TimeSlotId = null;
                lesson.RoomId = null;
                lesson.IsAutoPlaceFailed = true;
            }
        }

        // Sau khi thay đổi slot, ta Analyze lại conflicts để phản ánh đúng thực tế
        var newConflicts = _conflictReporter.Analyze(solved);
        solved.Conflicts.Clear();
        solved.Conflicts.AddRange(newConflicts);

        // Cập nhật lại score của schedule dựa trên trạng thái mới
        solved.Score = _scorer.CalculateScore(solved);

        return Result<Schedule>.SuccessResult(solved);
    }

    public async Task<Result<SolveScheduleResponse>> SolveAsync(string sessionId, SolveScheduleRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
            return Result<SolveScheduleResponse>.FailureResult("Request payload is required.");

        if (request.CourseSectionIds == null || request.CourseSectionIds.Count == 0)
            return Result<SolveScheduleResponse>.FailureResult("Please provide at least one CourseSectionId to solve.");

        // 1. Build Schedule template from DB
        var input = await _scenarioRepository.CreateScheduleFromSectionsAsync(
            request.CourseSectionIds,
            request.Name,
            cancellationToken);

        // 2. Solve
        var solvedRes = Solve(input, cancellationToken);
        if (!solvedRes.Success)
            return Result<SolveScheduleResponse>.FailureResult(solvedRes.Message);

        var solved = solvedRes.Data;

        // 3. Store in memory — NOT saved to DB yet. User must call /sessions/{sessionId}/save.
        _sessionStore.Store(sessionId, solved);

        return Result<SolveScheduleResponse>.SuccessResult(new SolveScheduleResponse
        {
            ScenarioId = sessionId,
            Source = "memory-session",
            HardScore = solved.Score.HardScore,
            SoftScore = solved.Score.SoftScore,
            Schedule = solved.ToResultDto()
        });
    }

    public async Task<Result<bool>> SaveScenarioAsync(string scenarioId, Schedule schedule, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scenarioId))
            return Result<bool>.FailureResult("scenarioId is required.");

        if (!int.TryParse(scenarioId, out int _))
            return Result<bool>.FailureResult("scenarioId must be an integer.");

        await _scenarioRepository.SaveScenarioAsync(schedule, cancellationToken);
        return Result<bool>.SuccessResult(true, "Scenario saved.");
    }

    public async Task<Result<SolveScheduleResponse>> GetResultAsync(string scenarioId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scenarioId))
            return Result<SolveScheduleResponse>.FailureResult("scenarioId is required.");

        Schedule? result = null;
        if (int.TryParse(scenarioId, out int parsedId))
            result = await _scenarioRepository.GetResultAsync(parsedId, cancellationToken);

        if (result is null)
            return Result<SolveScheduleResponse>.FailureResult($"Result for scenario '{scenarioId}' was not found.", statusCode: HttpStatusCode.NotFound);

        return Result<SolveScheduleResponse>.SuccessResult(new SolveScheduleResponse
        {
            ScenarioId = scenarioId,
            Source = "result-store",
            HardScore = result.Score.HardScore,
            SoftScore = result.Score.SoftScore,
            Schedule = result.ToResultDto()
        });
    }

    // ── Sprint 3 + Session Management ─────────────────────────────────────────

    public async Task<Result<SaveSessionResponse>> SaveSessionAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return Result<SaveSessionResponse>.FailureResult("sessionId is required.");

        var schedule = _sessionStore.Get(sessionId);
        if (schedule is null)
            return Result<SaveSessionResponse>.FailureResult(
                $"Session '{sessionId}' not found or has already been saved.",
                statusCode: HttpStatusCode.NotFound);

        await _scenarioRepository.SaveResultAsync(schedule, cancellationToken);
        _sessionStore.Remove(sessionId);

        return Result<SaveSessionResponse>.SuccessResult(new SaveSessionResponse
        {
            ScheduleId = schedule.Id,
            Message = $"Schedule saved successfully with ID {schedule.Id}."
        });
    }

    public Task<Result<LessonDetailResponse>> GetLessonDetailAsync(LessonDetailRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
            return Task.FromResult(Result<LessonDetailResponse>.FailureResult("Request is required."));

        var schedule = _sessionStore.Get(request.SessionId);
        if (schedule is null)
            return Task.FromResult(Result<LessonDetailResponse>.FailureResult(
                $"Session '{request.SessionId}' not found.",
                statusCode: HttpStatusCode.NotFound));

        var lesson = schedule.Lessons.FirstOrDefault(l => l.Id == request.LessonId);
        if (lesson is null)
            return Task.FromResult(Result<LessonDetailResponse>.FailureResult($"Lesson {request.LessonId} not found.", statusCode: HttpStatusCode.NotFound));

        var teachers = schedule.GetAllTeachers(lesson);
        var groups = schedule.GetStudentGroups(lesson);
        var course = schedule.GetCourse(lesson);
        var slot = lesson.TimeSlotId.HasValue ? schedule.TimeSlots.FirstOrDefault(ts => ts.Id == lesson.TimeSlotId) : null;
        var room = lesson.RoomId.HasValue ? schedule.Rooms.FirstOrDefault(r => r.Id == lesson.RoomId) : null;

        var allConflicts = _conflictReporter.Analyze(schedule);
        var lessonConflicts = allConflicts
            .Where(c => c.AffectedEntityIds.Contains(lesson.Id))
            .Select(c => new ScheduleConflictDto
            {
                Id = c.Id,
                ScheduleId = c.ScheduleId,
                ConflictType = c.ConflictType,
                Level = c.Level,
                Description = c.Description,
                AffectedEntityIds = c.AffectedEntityIds
            }).ToList();

        string? timeLabel = null;
        if (slot != null)
        {
            var daySlots = schedule.TimeSlots
                .Where(ts => ts.DayOfWeek == slot.DayOfWeek)
                .OrderBy(ts => ts.StartTime)
                .ToList();
            var startIndex = daySlots.FindIndex(ts => ts.Id == slot.Id);
            if (startIndex >= 0)
            {
                var duration = lesson.SessionDuration > 0 ? lesson.SessionDuration : 1;
                var endIndex = Math.Min(startIndex + duration - 1, daySlots.Count - 1);
                var endSlot = daySlots[endIndex];
                timeLabel = $"{slot.DayOfWeek} {slot.StartTime:hh\\:mm}–{endSlot.EndTime:hh\\:mm}";
            }
            else
            {
                timeLabel = $"{slot.DayOfWeek} {slot.StartTime:hh\\:mm}–{slot.EndTime:hh\\:mm}";
            }
        }

        var teacherConditions = new List<string>();
        foreach (var t in teachers)
        {
            if (!string.IsNullOrWhiteSpace(t.SpecificRequirements))
                teacherConditions.Add($"{t.Name}: {t.SpecificRequirements}");
            
            var windows = schedule.AvailableWindows
                .Where(w => w.EntityType == SortSchedule.Domain.Enums.AvailableWindowEntityType.Teacher && w.EntityId == t.Id)
                .ToList();
            if (windows.Any())
            {
                var windowStrs = windows.Select(w => $"{w.DayOfWeek} ({w.StartTime:hh\\:mm}-{w.EndTime:hh\\:mm})");
                teacherConditions.Add($"{t.Name} chỉ rảnh: {string.Join(", ", windowStrs)}");
            }
        }

        var response = new LessonDetailResponse
        {
            LessonId = lesson.Id,
            CourseName = course?.Name ?? $"Subject#{lesson.SubjectId}",
            TeacherNames = teachers.Select(t => t.Name).ToList(),
            StudentGroupNames = groups.Select(g => g.Year.HasValue ? $"{g.Name} (Năm {g.Year})" : g.Name).ToList(),
            TimeSlotLabel = timeLabel,
            RoomName = room?.Name,
            IsPinned = lesson.IsPinned,
            IsAutoPlaceFailed = lesson.IsAutoPlaceFailed,
            ActiveConflicts = lessonConflicts,
            TeacherConditions = teacherConditions
        };

        return Task.FromResult(Result<LessonDetailResponse>.SuccessResult(response));
    }

    public Task<Result<EvaluateMoveResponse>> EvaluateMoveAsync(EvaluateMoveRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
            return Task.FromResult(Result<EvaluateMoveResponse>.FailureResult("Request is required."));

        var schedule = _sessionStore.Get(request.SessionId);
        if (schedule is null)
            return Task.FromResult(Result<EvaluateMoveResponse>.FailureResult(
                $"Session '{request.SessionId}' not found.",
                statusCode: HttpStatusCode.NotFound));

        var eval = _incrementalScorer.EvaluateMoves(
            schedule,
            request.Moves.Select(m => (m.LessonId, m.NewTimeSlotId, m.NewRoomId)));

        var response = new EvaluateMoveResponse
        {
            OldHardScore = eval.OriginalScore.HardScore,
            NewHardScore = eval.NewScore.HardScore,
            HardScoreDelta = eval.ScoreDelta.HardScore,
            AddedConflicts = eval.AddedConflicts.Select(c => new ScheduleConflictDto
            {
                Id = c.Id, ScheduleId = c.ScheduleId, ConflictType = c.ConflictType,
                Level = c.Level, Description = c.Description, AffectedEntityIds = c.AffectedEntityIds
            }).ToList(),
            ResolvedConflicts = eval.ResolvedConflicts.Select(c => new ScheduleConflictDto
            {
                Id = c.Id, ScheduleId = c.ScheduleId, ConflictType = c.ConflictType,
                Level = c.Level, Description = c.Description, AffectedEntityIds = c.AffectedEntityIds
            }).ToList()
        };

        return Task.FromResult(Result<EvaluateMoveResponse>.SuccessResult(response));
    }

    public Task<Result<ApplyMoveResponse>> ApplyMoveAsync(ApplyMoveRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
            return Task.FromResult(Result<ApplyMoveResponse>.FailureResult("Request is required."));

        var schedule = _sessionStore.Get(request.SessionId);
        if (schedule is null)
            return Task.FromResult(Result<ApplyMoveResponse>.FailureResult(
                $"Session '{request.SessionId}' not found.",
                statusCode: HttpStatusCode.NotFound));

        foreach (var move in request.Moves)
        {
            var lesson = schedule.Lessons.FirstOrDefault(l => l.Id == move.LessonId);
            if (lesson != null)
            {
                lesson.TimeSlotId = move.NewTimeSlotId;
                lesson.RoomId = move.NewRoomId;
            }
        }

        var newConflicts = _conflictReporter.Analyze(schedule);
        schedule.Conflicts.Clear();
        schedule.Conflicts.AddRange(newConflicts);
        schedule.Score = _scorer.CalculateScore(schedule);

        return Task.FromResult(Result<ApplyMoveResponse>.SuccessResult(new ApplyMoveResponse 
        { 
            Success = true,
            Conflicts = newConflicts.Select(c => new ScheduleConflictDto
            {
                Id = c.Id,
                ScheduleId = c.ScheduleId,
                ConflictType = c.ConflictType,
                Level = c.Level,
                Description = c.Description,
                AffectedEntityIds = c.AffectedEntityIds
            }).ToList(),
            NewHardScore = schedule.Score.HardScore,
            NewSoftScore = schedule.Score.SoftScore
        }));
    }

    public async Task<Result<bool>> RegisterAvailableWindowAsync(RegisterAvailableWindowRequest request, CancellationToken cancellationToken = default)
    {
        await _scenarioRepository.AddAvailableWindowAsync(new AvailableWindow
        {
            EntityType = request.EntityType,
            EntityId = request.EntityId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime
        }, cancellationToken);
        return Result<bool>.SuccessResult(true, "Available window registered.");
    }

    public async Task<Result<bool>> DeleteAvailableWindowAsync(int id, CancellationToken cancellationToken = default)
    {
        await _scenarioRepository.DeleteAvailableWindowAsync(id, cancellationToken);
        return Result<bool>.SuccessResult(true, "Available window deleted.");
    }

    public async Task<Result<bool>> RegisterLecturerConstraintAsync(RegisterConstraintRequest request, CancellationToken cancellationToken = default)
    {
        await _scenarioRepository.AddLecturerConstraintAsync(new LecturerConstraint
        {
            TeacherId = request.TeacherId,
            TimeSlotId = request.TimeSlotId,
            IsPreferred = request.IsPreferred,
            Weight = request.Weight
        }, cancellationToken);
        return Result<bool>.SuccessResult(true, "Lecturer constraint registered.");
    }

    public async Task<Result<bool>> DeleteLecturerConstraintAsync(int id, CancellationToken cancellationToken = default)
    {
        await _scenarioRepository.DeleteLecturerConstraintAsync(id, cancellationToken);
        return Result<bool>.SuccessResult(true, "Lecturer constraint deleted.");
    }
}

