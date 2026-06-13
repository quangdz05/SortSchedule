using Infrastructure.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Common;
using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Application.Abstractions.Repositories;
using SortSchedule.Application.DTOs.Schedules;
using SortSchedule.Controllers.Common;
using SortSchedule.Domain.Enums;

namespace SortSchedule.Controllers;

[ApiController]
[Route("api/schedule")]
public sealed class ScheduleController(
    IScheduleOrchestrator orchestrator,
    ISolverJobService jobService,
    IScheduleScenarioRepository repository,
    IScheduleSessionStore sessionStore,
    IScheduleScorer scorer) : BaseController
{
    private readonly IScheduleOrchestrator _orchestrator = orchestrator;
    private readonly ISolverJobService _jobService = jobService;
    private readonly IScheduleScenarioRepository _repository = repository;
    private readonly IScheduleSessionStore _sessionStore = sessionStore;
    private readonly IScheduleScorer _scorer = scorer;

    [HasPermission("Schedule", PermissionAction.Manage)]
    [HttpPost("scenarios/{scenarioId}")]
    public async Task<IActionResult> SaveScenario(string scenarioId, [FromBody] ScheduleDto schedule, CancellationToken cancellationToken)
        => await HandleActionAsync(_orchestrator.SaveScenarioAsync(scenarioId, schedule.ToDomain(), cancellationToken));

    [HasPermission("Schedule", PermissionAction.Manage)]
    [HttpPost("solve")]
    public async Task<IActionResult> Solve([FromBody] SolveScheduleRequest request, CancellationToken cancellationToken)
        => await HandleActionAsync(EnqueueSolveJobAsync(request, cancellationToken));

    [HasPermission("Schedule", PermissionAction.Read)]
    [HttpGet("solve/{jobId}")]
    public Task<IActionResult> GetSolveStatus(string jobId)
        => HandleActionAsync(Task.FromResult(Result<SolveJobStatusResponse>.SuccessResult(_jobService.GetStatus(jobId))));

    [HasPermission("Schedule", PermissionAction.Read)]
    [HttpGet("result/{scenarioId}")]
    public async Task<IActionResult> GetResult(string scenarioId, CancellationToken cancellationToken)
        => await HandleActionAsync(_orchestrator.GetResultAsync(scenarioId, cancellationToken));

    [HasPermission("Schedule", PermissionAction.Read)]
    [HttpPost("evaluate-move")]
    public async Task<IActionResult> EvaluateMove([FromBody] EvaluateMoveRequest request, CancellationToken cancellationToken)
        => await HandleActionAsync(_orchestrator.EvaluateMoveAsync(request, cancellationToken));

    [HasPermission("Schedule", PermissionAction.Manage)]
    [HttpPost("apply-move")]
    public async Task<IActionResult> ApplyMove([FromBody] ApplyMoveRequest request, CancellationToken cancellationToken)
        => await HandleActionAsync(_orchestrator.ApplyMoveAsync(request, cancellationToken));

    [HasPermission("Schedule", PermissionAction.Read)]
    [HttpPost("hover-lesson")]
    public async Task<IActionResult> HoverLesson([FromBody] LessonDetailRequest request, CancellationToken cancellationToken)
        => await HandleActionAsync(_orchestrator.GetLessonDetailAsync(request, cancellationToken));

    /// <summary>
    /// Lấy danh sách tất cả các lớp học phần cần được xếp lịch (Master Backlog).
    /// </summary>
    [HasPermission("Schedule", PermissionAction.Read)]
    [HttpGet("pending-sections")]
    public async Task<IActionResult> GetPendingSections(CancellationToken cancellationToken)
        => await HandleActionAsync(
            Task.FromResult(Result<GetPendingCourseSectionsResponse>.SuccessResult(
                await _repository.GetAllPendingSectionsAsync(cancellationToken))));

    /// <summary>
    /// Lưu lịch đang giữ trên memory vào Database.
    /// Chỉ gọi sau khi người dùng đã kiểm tra và chỉnh sửa xong.
    /// SessionId = JobId nhận được từ bước solve.
    /// </summary>
    [HasPermission("Schedule", PermissionAction.Manage)]
    [HttpPost("sessions/{sessionId}/save")]
    public async Task<IActionResult> SaveSession(string sessionId, CancellationToken cancellationToken)
        => await HandleActionAsync(_orchestrator.SaveSessionAsync(sessionId, cancellationToken));

    /// <summary>
    /// DEBUG: Trả về điểm chi tiết từng hard constraint của session đang lưu trong memory.
    /// Dùng để xác định constraint nào đang gây ra hardScore âm.
    /// </summary>
    [HasPermission("Schedule", PermissionAction.Read)]
    [HttpGet("sessions/{sessionId}/score-debug")]
    public IActionResult ScoreDebug(string sessionId)
    {
        var schedule = _sessionStore.Get(sessionId);
        if (schedule is null)
            return NotFound(new { message = $"Session '{sessionId}' not found." });

        var breakdown = _scorer.CalculateScoreDetailed(schedule);
        var total = breakdown.Values.Sum();
        return Ok(new
        {
            sessionId,
            totalHardScore = total,
            breakdown = breakdown.Where(kv => kv.Value != 0)
                                 .OrderBy(kv => kv.Value)
                                 .ToDictionary(kv => kv.Key, kv => kv.Value)
        });
    }

    private async Task<Result<SolveJobStatusResponse>> EnqueueSolveJobAsync(SolveScheduleRequest request, CancellationToken cancellationToken)
    {
        if (request is null)
            return Result<SolveJobStatusResponse>.FailureResult("Request payload is required.");

        var jobId = await _jobService.EnqueueAsync(request, cancellationToken);
        return Result<SolveJobStatusResponse>.SuccessResult(new SolveJobStatusResponse
        {
            JobId = jobId,
            Status = SolveStatus.Queued
        });
    }
}
