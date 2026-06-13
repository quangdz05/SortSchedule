using Infrastructure.Authorization;
using Microsoft.AspNetCore.Mvc;
using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Application.Abstractions.Repositories;
using SortSchedule.Application.DTOs.Schedules;
using SortSchedule.Controllers.Common;
using SortSchedule.Domain.Enums;

namespace SortSchedule.Controllers;

[ApiController]
[Route("api/constraints")]
public sealed class ConstraintController(IScheduleOrchestrator orchestrator) : BaseController
{
    private readonly IScheduleOrchestrator _orchestrator = orchestrator;

    [HasPermission("Schedule", PermissionAction.Manage)]
    [HttpPost("available-windows")]
    public async Task<IActionResult> RegisterAvailableWindow([FromBody] RegisterAvailableWindowRequest request, CancellationToken cancellationToken)
        => await HandleActionAsync(_orchestrator.RegisterAvailableWindowAsync(request, cancellationToken));

    [HasPermission("Schedule", PermissionAction.Manage)]
    [HttpDelete("available-windows/{id:int}")]
    public async Task<IActionResult> DeleteAvailableWindow(int id, CancellationToken cancellationToken)
        => await HandleActionAsync(_orchestrator.DeleteAvailableWindowAsync(id, cancellationToken));

    [HasPermission("Schedule", PermissionAction.Manage)]
    [HttpPost("lecturer")]
    public async Task<IActionResult> RegisterLecturerConstraint([FromBody] RegisterConstraintRequest request, CancellationToken cancellationToken)
        => await HandleActionAsync(_orchestrator.RegisterLecturerConstraintAsync(request, cancellationToken));

    [HasPermission("Schedule", PermissionAction.Manage)]
    [HttpDelete("lecturer/{id:int}")]
    public async Task<IActionResult> DeleteLecturerConstraint(int id, CancellationToken cancellationToken)
        => await HandleActionAsync(_orchestrator.DeleteLecturerConstraintAsync(id, cancellationToken));
}
