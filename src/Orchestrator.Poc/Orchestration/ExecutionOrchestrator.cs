using System.Diagnostics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Orchestrator.Poc.Agents;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Models;

namespace Orchestrator.Poc.Orchestration;

public sealed class ExecutionOrchestrator(
    IntentRouter router,
    SpecialistRegistry registry,
    AgentModelRequest modelRequest,
    IOptions<ModelOptions> options,
    SessionHistory history) : IExecutionOrchestrator
{
    public async Task<ExecutionResult> ExecuteAsync(ExecutionRequest request)
    {
        DateTimeOffset startedAt = DateTimeOffset.UtcNow;
        long started = Stopwatch.GetTimestamp();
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
            RoutingResult route = await router.RouteAsync(messages, request.Cancellation);
            routerUsage = route.Usage;
            decision = route.Decision;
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
            if (request.Source == InvocationSource.Interactive &&
                status is ExecutionStatus.Completed or ExecutionStatus.ClarificationRequired)
            {
                history.AppendExchange(request.SessionId, request.Prompt, text);
            }

            return new ExecutionResult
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
                RouterUsage = routerUsage,
                SpecialistUsage = specialistUsage,
                ErrorCode = errorCode,
                ErrorMessage = errorCode is null ? null : text
            };
        }
    }
}
