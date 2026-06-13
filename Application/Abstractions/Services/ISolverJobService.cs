using SortSchedule.Application.DTOs.Schedules;

namespace SortSchedule.Application.Abstractions.Services;

public interface ISolverJobService
{
    Task<string> EnqueueAsync(SolveScheduleRequest request, CancellationToken cancellationToken = default);

    SolveJobStatusResponse GetStatus(string jobId);
}
