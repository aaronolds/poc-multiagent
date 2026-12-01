using System.Diagnostics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Orchestrator.Poc.Agents;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Diagnostics;
using Orchestrator.Poc.Models;

namespace Orchestrator.Poc.Orchestration;

public sealed class ExecutionOrchestrator(
    IntentRouter router,
    SpecialistRegistry registry,
    AgentModelRequest modelRequest,
    IOptions<ModelOptions> options,
    SessionHistory history,
    ExecutionDiagnostics? diagnostics = null) : IExecutionOrchestrator
{
    public async Task<ExecutionResult> ExecuteAsync(ExecutionRequest request)
    {
        DateTimeOffset startedAt = DateTimeOffset.UtcNow;
        long started = Stopwatch.GetTimestamp();
        ExecutionDiagnostics telemetry = diagnostics ?? ExecutionDiagnostics.None;
        using var scope = telemetry.BeginScope(request);
        using var activity = ExecutionDiagnostics.Start(request, "execution");
        Activity? routerActivity = null;
        Activity? specialistActivity = null;
        long? routerStarted = null;
        long? specialistStarted = null;
        long? routerElapsed = null;
        long? specialistElapsed = null;
        RoutingDecision? decision = null;
        ModelUsage? routerUsage = null;
        ModelUsage? specialistUsage = null;
        try
        {
            request.Cancellation.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(request.Prompt) || !Enum.IsDefined(request.Source) ||
                request.RequestId == Guid.Empty || request.SessionId == Guid.Empty ||
                request.Context is null || (request.Source == InvocationSource.Scheduled && request.Context.Count > 0) ||
                request.Context.Any(message =>
                    message is null || (message.Role != ChatRole.User && message.Role != ChatRole.Assistant)))
            {
                return Finish(ExecutionStatus.Failed, "The execution request is invalid.", "InvalidRequest");
            }

            IReadOnlyList<ChatMessage> context = request.Source == InvocationSource.Interactive
                ? history.GetContext(request.SessionId)
                : [];
            ChatMessage[] messages = [
                .. context,
                .. request.Context.Select(message => message.Clone()),
                new(ChatRole.User, request.Prompt)
            ];
            routerStarted = Stopwatch.GetTimestamp();
            routerActivity = ExecutionDiagnostics.Start(request, "router");
            routerUsage = new ModelUsage(options.Value.Router!.DeploymentName);
            RoutingResult route = await router.RouteAsync(messages, request.Cancellation);
            routerUsage = route.Usage ?? routerUsage;
            decision = route.Decision;
            routerElapsed = (long)Stopwatch.GetElapsedTime(routerStarted.Value).TotalMilliseconds;
            telemetry.CompleteStage(routerActivity, request, "router",
                decision is not null
                    ? decision.RequiresClarification ? ExecutionStatus.ClarificationRequired : ExecutionStatus.Completed
                    : route.ErrorCode == "Cancelled" ? ExecutionStatus.Cancelled : ExecutionStatus.Failed,
                routerElapsed.Value, routerUsage, decision, route.ErrorCode);
            routerActivity?.Dispose();
            routerActivity = null;
            if (decision is null)
            {
                return Finish(route.ErrorCode == "Cancelled" ? ExecutionStatus.Cancelled : ExecutionStatus.Failed,
                    route.ErrorMessage!, route.ErrorCode);
            }

            if (decision.RequiresClarification)
            {
                return Finish(ExecutionStatus.ClarificationRequired, decision.Reason);
            }

            if (decision.AgentId is null || !registry.TryGet(decision.AgentId, out var specialist))
            {
                decision = null;
                return Finish(ExecutionStatus.Failed, "The router returned an invalid routing decision.", "InvalidRoute");
            }

            ModelSettings settings = options.Value.Specialist;
            specialistUsage = new ModelUsage(settings.DeploymentName);
            specialistStarted = Stopwatch.GetTimestamp();
            specialistActivity = ExecutionDiagnostics.Start(request, "specialist");
            // Do not replay a specialist invocation: its first outcome is the outcome for this request.
            var response = await modelRequest.RunAsync(
                specialist, messages, settings, request.Cancellation, retryTransientFailures: false);
            specialistUsage = new ModelUsage(
                settings.DeploymentName, response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount);
            return Finish(ExecutionStatus.Completed, response.Text);
        }
        catch (OperationCanceledException)
        {
            return Finish(ExecutionStatus.Cancelled, "The execution was canceled.", "Cancelled");
        }
        catch (Exception exception)
        {
            string message = ModelRequestErrors.GetMessage(exception) ?? "The execution failed.";
            return Finish(ExecutionStatus.Failed, message, ModelRequestErrors.GetCode(exception));
        }

        ExecutionResult Finish(ExecutionStatus status, string text, string? errorCode = null)
        {
            if (routerStarted.HasValue && !routerElapsed.HasValue)
            {
                routerElapsed = (long)Stopwatch.GetElapsedTime(routerStarted.Value).TotalMilliseconds;
                telemetry.CompleteStage(routerActivity, request, "router", status, routerElapsed.Value,
                    routerUsage, decision, errorCode);
                routerActivity?.Dispose();
            }

            if (specialistStarted.HasValue)
            {
                specialistElapsed = (long)Stopwatch.GetElapsedTime(specialistStarted.Value).TotalMilliseconds;
                telemetry.CompleteStage(specialistActivity, request, "specialist", status, specialistElapsed.Value,
                    specialistUsage, decision, errorCode);
                specialistActivity?.Dispose();
            }

            if (request.Source == InvocationSource.Interactive &&
                status is ExecutionStatus.Completed or ExecutionStatus.ClarificationRequired)
            {
                history.AppendExchange(request.SessionId, request.Prompt, text);
            }

            var result = new ExecutionResult
            {
                RequestId = request.RequestId,
                Source = request.Source,
                SessionId = request.SessionId,
                JobId = request.JobId,
                RequestedAtUtc = request.RequestedAtUtc,
                SelectedAgent = decision?.AgentId,
                RoutingReason = decision?.Reason,
                Status = status,
                ResponseText = text,
                StartedAtUtc = startedAt,
                CompletedAtUtc = DateTimeOffset.UtcNow,
                ElapsedMs = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                RouterElapsedMs = routerElapsed,
                SpecialistElapsedMs = specialistElapsed,
                RouterUsage = routerUsage,
                SpecialistUsage = specialistUsage,
                ErrorCode = errorCode,
                ErrorMessage = errorCode is null ? null : text
            };
            telemetry.CompleteExecution(activity, result);
            return result;
        }
    }
}
