using SortSchedule.Domain.Entities;
using SortSchedule.Application.DTOs.Schedules;
using Shared.Common;

namespace SortSchedule.Application.Abstractions.Services;

public interface IScheduleOrchestrator
{
    Result<Schedule> Solve(Schedule schedule, CancellationToken cancellationToken = default);

    Task<Result<SolveScheduleResponse>> SolveAsync(string sessionId, SolveScheduleRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> SaveScenarioAsync(string scenarioId, Schedule schedule, CancellationToken cancellationToken = default);

    Task<Result<SolveScheduleResponse>> GetResultAsync(string scenarioId, CancellationToken cancellationToken = default);

    /// <summary>Lưu session đang giữ trên memory vào DB. Trả về ScheduleId thực tế.</summary>
    Task<Result<SaveSessionResponse>> SaveSessionAsync(string sessionId, CancellationToken cancellationToken = default);

    // Sprint 3
    Task<Result<LessonDetailResponse>> GetLessonDetailAsync(LessonDetailRequest request, CancellationToken cancellationToken = default);

    Task<Result<EvaluateMoveResponse>> EvaluateMoveAsync(EvaluateMoveRequest request, CancellationToken cancellationToken = default);

    Task<Result<ApplyMoveResponse>> ApplyMoveAsync(ApplyMoveRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> RegisterAvailableWindowAsync(RegisterAvailableWindowRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteAvailableWindowAsync(int id, CancellationToken cancellationToken = default);

    Task<Result<bool>> RegisterLecturerConstraintAsync(RegisterConstraintRequest request, CancellationToken cancellationToken = default);

    Task<Result<bool>> DeleteLecturerConstraintAsync(int id, CancellationToken cancellationToken = default);
}

