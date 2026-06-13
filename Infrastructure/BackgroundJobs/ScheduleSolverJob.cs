using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SortSchedule.Application.Abstractions.Services;
using SortSchedule.Application.Abstractions.Repositories;
using SortSchedule.Application.DTOs.Schedules;
using SortSchedule.Domain.Enums;

namespace SortSchedule.Infrastructure.BackgroundJobs;

public sealed class ScheduleSolverJob(
    Channel<SolverJobRequest> channel,
    SolverJobService jobService,
    IServiceScopeFactory scopeFactory,
    ILogger<ScheduleSolverJob> logger) : BackgroundService
{
    private readonly ChannelReader<SolverJobRequest> _reader = channel.Reader;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ScheduleSolverJob started.");

        await foreach (var job in _reader.ReadAllAsync(stoppingToken))
        {
            await ProcessJobAsync(job, stoppingToken);
        }

        logger.LogInformation("ScheduleSolverJob stopped.");
    }

    private async Task ProcessJobAsync(SolverJobRequest job, CancellationToken stoppingToken)
    {
        logger.LogInformation("Processing job {JobId}.", job.JobId);

        jobService.Update(job.JobId, new SolveJobStatusResponse
        {
            JobId = job.JobId,
            Status = SolveStatus.Running,
            Progress = new SolverProgressDto { Phase = "Initializing", Percentage = 0 }
        });

        try
        {
            // Create a new DI scope per job (orchestrator is Transient/Scoped)
            await using var scope = scopeFactory.CreateAsyncScope();
            var orchestrator = scope.ServiceProvider.GetRequiredService<IScheduleOrchestrator>();

            jobService.Update(job.JobId, new SolveJobStatusResponse
            {
                JobId = job.JobId,
                Status = SolveStatus.Running,
                Progress = new SolverProgressDto { Phase = "Solving", Percentage = 20 }
            });

            var result = await orchestrator.SolveAsync(job.JobId, job.Request, stoppingToken);

            if (result.Success && result.Data is not null)
            {
                jobService.Update(job.JobId, new SolveJobStatusResponse
                {
                    JobId = job.JobId,
                    Status = SolveStatus.Completed,
                    Progress = new SolverProgressDto { Phase = "Done", Percentage = 100 },
                    Result = result.Data
                });

                logger.LogInformation("Job {JobId} completed. Hard={Hard} Soft={Soft}.",
                    job.JobId, result.Data.HardScore, result.Data.SoftScore);
            }
            else
            {
                var error = string.IsNullOrWhiteSpace(result.Message) ? "Solve failed." : result.Message;
                jobService.Update(job.JobId, new SolveJobStatusResponse
                {
                    JobId = job.JobId,
                    Status = SolveStatus.Failed,
                    Error = error
                });

                logger.LogWarning("Job {JobId} failed: {Error}.", job.JobId, error);
            }
        }
        catch (OperationCanceledException)
        {
            jobService.Update(job.JobId, new SolveJobStatusResponse
            {
                JobId = job.JobId,
                Status = SolveStatus.Failed,
                Error = "Job was cancelled."
            });
        }
        catch (Exception ex)
        {
            jobService.Update(job.JobId, new SolveJobStatusResponse
            {
                JobId = job.JobId,
                Status = SolveStatus.Failed,
                Error = ex.Message
            });

            logger.LogError(ex, "Job {JobId} threw an unhandled exception.", job.JobId);
        }
    }
}
