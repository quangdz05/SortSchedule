using SortSchedule.Application.DTOs.Schedules;

namespace SortSchedule.Infrastructure.BackgroundJobs;

public sealed record SolverJobRequest(string JobId, SolveScheduleRequest Request);
