using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Diagnostics;
using Orchestrator.Poc.Orchestration;

namespace Orchestrator.Poc.Scheduling;

public sealed class ScheduledPromptWorker(
    IOptions<SchedulingOptions> options,
    IExecutionOrchestrator orchestrator,
    IScheduledResultStore store,
    TimeProvider timeProvider,
    ILogger<ScheduledPromptWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Task.WhenAll(options.Value.Jobs.Where(job => job.Enabled)
            .Select(job => RunJobAsync(job, stoppingToken)));
    }

    private async Task RunJobAsync(ScheduledJobOptions job, CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(job.IntervalMinutes), timeProvider);
        Task activeRun = Task.CompletedTask;
        try
        {
            if (job.RunOnStartup && !stoppingToken.IsCancellationRequested)
            {
                activeRun = RunOccurrenceAsync(CreateRequest(), stoppingToken);
            }

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                stoppingToken.ThrowIfCancellationRequested();
                ExecutionRequest request = CreateRequest();
                if (!activeRun.IsCompleted)
                {
                    await SaveAsync(TerminalResult(request, ExecutionStatus.Skipped,
                        "The previous occurrence of this job is still active.", "JobAlreadyRunning",
                        request.RequestedAtUtc, timeProvider.GetTimestamp()));
                }
                else
                {
                    activeRun = RunOccurrenceAsync(request, stoppingToken);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            await activeRun;
        }

        ExecutionRequest CreateRequest() => new()
        {
            Source = InvocationSource.Scheduled,
            Prompt = job.Prompt,
            JobId = job.JobId,
            RequestedAtUtc = timeProvider.GetUtcNow(),
            Cancellation = stoppingToken
        };
    }

    private async Task RunOccurrenceAsync(ExecutionRequest request, CancellationToken stoppingToken)
    {
        using var activity = ExecutionDiagnostics.Start(request, "scheduled");
        DateTimeOffset startedAt = timeProvider.GetUtcNow();
        long started = timeProvider.GetTimestamp();
        ExecutionResult result;
        try
        {
            stoppingToken.ThrowIfCancellationRequested();
            result = await orchestrator.ExecuteAsync(request);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            result = TerminalResult(request, ExecutionStatus.Cancelled,
                "The execution was canceled.", "Cancelled", startedAt, started);
        }
        catch (Exception)
        {
            result = TerminalResult(request, ExecutionStatus.Failed,
                "The scheduled execution failed.", "ExecutionFailure", startedAt, started);
        }

        await SaveAsync(result);
        ExecutionDiagnostics.SetOutcome(activity, result.Status, result.ElapsedMs,
            result.SelectedAgent, errorCode: result.ErrorCode);
    }

    private ExecutionResult TerminalResult(
        ExecutionRequest request, ExecutionStatus status, string message, string code,
        DateTimeOffset startedAt, long started)
    {
        return new ExecutionResult
        {
            RequestId = request.RequestId,
            Source = request.Source,
            SessionId = request.SessionId,
            JobId = request.JobId,
            RequestedAtUtc = request.RequestedAtUtc,
            Status = status,
            ResponseText = message,
            StartedAtUtc = startedAt,
            CompletedAtUtc = timeProvider.GetUtcNow(),
            ElapsedMs = (long)timeProvider.GetElapsedTime(started).TotalMilliseconds,
            ErrorCode = code,
            ErrorMessage = message
        };
    }

    private async Task SaveAsync(ExecutionResult result)
    {
        using var activity = ExecutionDiagnostics.Start(new ExecutionRequest
        {
            RequestId = result.RequestId,
            Source = result.Source,
            SessionId = result.SessionId,
            JobId = result.JobId,
            Prompt = ""
        }, "scheduled.persist");
        // Shutdown cancels model work, not the best-effort write of its terminal outcome.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            string path = await store.SaveAsync(result, timeout.Token).WaitAsync(timeout.Token);
            ExecutionDiagnostics.SetOutcome(activity, result.Status, result.ElapsedMs,
                result.SelectedAgent, errorCode: result.ErrorCode);
            logger.LogInformation("Scheduled job {JobId}, request {RequestId}, source {Source}: {Status}, " +
                "{ElapsedMs} ms, agent {SelectedAgent}, error {ErrorCode}. Saved to {ResultPath}.",
                result.JobId, result.RequestId, result.Source, result.Status, result.ElapsedMs,
                result.SelectedAgent, result.ErrorCode, path);
        }
        catch (Exception)
        {
            ExecutionDiagnostics.SetOutcome(activity, ExecutionStatus.Failed, result.ElapsedMs,
                result.SelectedAgent, errorCode: "PersistenceFailure");
            logger.LogError("Scheduled result could not be saved for job {JobId}, request {RequestId}, " +
                "source {Source}, status {Status}, {ElapsedMs} ms, error {ErrorCode}.",
                result.JobId, result.RequestId, result.Source, result.Status, result.ElapsedMs, "PersistenceFailure");
        }
    }
}
