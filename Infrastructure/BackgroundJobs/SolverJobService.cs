using System.Collections.Concurrent;
using System.Threading.Channels;
using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Application.Abstractions.Repositories;
using SortSchedule.Application.DTOs.Schedules;
using SortSchedule.Domain.Enums;

namespace SortSchedule.Infrastructure.BackgroundJobs;

public sealed class SolverJobService(Channel<SolverJobRequest> channel) : ISolverJobService
{
    private readonly ChannelWriter<SolverJobRequest> _writer = channel.Writer;
    private readonly ConcurrentDictionary<string, SolveJobStatusResponse> _states = new(StringComparer.OrdinalIgnoreCase);

    public async Task<string> EnqueueAsync(SolveScheduleRequest request, CancellationToken cancellationToken = default)
    {
        var jobId = Guid.NewGuid().ToString("N")[..12]; // short readable ID

        var queued = new SolveJobStatusResponse
        {
            JobId = jobId,
            Status = SolveStatus.Queued
        };
        _states[jobId] = queued;

        await _writer.WriteAsync(new SolverJobRequest(jobId, request), cancellationToken);
        return jobId;
    }

    public SolveJobStatusResponse GetStatus(string jobId)
    {
        if (_states.TryGetValue(jobId, out var state)) return state;

        return new SolveJobStatusResponse
        {
            JobId = jobId,
            Status = SolveStatus.Queued,
            Error = "Job not found. It may have expired."
        };
    }

    // Called internally by ScheduleSolverJob to update state
    internal void Update(string jobId, SolveJobStatusResponse state) => _states[jobId] = state;
}
