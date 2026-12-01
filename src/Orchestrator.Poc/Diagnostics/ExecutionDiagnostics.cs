using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Orchestrator.Poc.Orchestration;

namespace Orchestrator.Poc.Diagnostics;

public sealed class ExecutionDiagnostics(ILogger<ExecutionDiagnostics> logger)
{
    public const string SourceName = "Orchestrator.Poc";
    public static readonly ActivitySource ActivitySource = new(SourceName);
    public static ExecutionDiagnostics None { get; } = new(NullLogger<ExecutionDiagnostics>.Instance);

    public IDisposable? BeginScope(ExecutionRequest request) => logger.BeginScope(new Dictionary<string, object?>
    {
        ["RequestId"] = request.RequestId,
        ["Source"] = request.Source.ToString(),
        ["SessionId"] = request.SessionId,
        ["JobId"] = request.JobId
    });

    public static Activity? Start(ExecutionRequest request, string name)
    {
        Activity? activity = ActivitySource.StartActivity(name);
        activity?.SetTag("request.id", request.RequestId.ToString());
        activity?.SetTag("invocation.source", request.Source.ToString());
        activity?.SetTag("session.id", request.SessionId.ToString());
        activity?.SetTag("job.id", request.JobId);
        return activity;
    }

    public void CompleteStage(Activity? activity, ExecutionRequest request, string stage, ExecutionStatus status,
        long elapsedMs, ModelUsage? usage, RoutingDecision? decision, string? errorCode)
    {
        SetOutcome(activity, status, elapsedMs, decision?.AgentId, Reason(decision), errorCode);
        SetUsage(activity, "model", usage);
        activity?.Stop();
        logger.LogInformation(
            "Model stage {Stage}: {Status}, {ElapsedMs} ms, model {ModelId}, agent {SelectedAgent}, " +
            "reason {RoutingReason}, input {InputTokens}, output {OutputTokens}, error {ErrorCode}. " +
            "Request {RequestId}, source {Source}, job {JobId}.",
            stage, status, elapsedMs, usage?.ModelId, decision?.AgentId, Reason(decision),
            usage?.InputTokens, usage?.OutputTokens, errorCode, request.RequestId, request.Source, request.JobId);
    }

    public void CompleteExecution(Activity? activity, ExecutionResult result)
    {
        string? reason = Reason(result.SelectedAgent, result.Status == ExecutionStatus.ClarificationRequired);
        SetOutcome(activity, result.Status, result.ElapsedMs, result.SelectedAgent, reason, result.ErrorCode);
        SetUsage(activity, "router", result.RouterUsage);
        SetUsage(activity, "specialist", result.SpecialistUsage);
        activity?.SetTag("router.elapsed_ms", result.RouterElapsedMs);
        activity?.SetTag("specialist.elapsed_ms", result.SpecialistElapsedMs);
        logger.LogInformation(
            "Execution {Status}, agent {SelectedAgent}, reason {RoutingReason}, {ElapsedMs} ms, " +
            "router {RouterElapsedMs} ms, specialist {SpecialistElapsedMs} ms, error {ErrorCode}. " +
            "Request {RequestId}, source {Source}, job {JobId}.",
            result.Status, result.SelectedAgent, reason, result.ElapsedMs, result.RouterElapsedMs,
            result.SpecialistElapsedMs, result.ErrorCode, result.RequestId, result.Source, result.JobId);
    }

    public static void SetOutcome(Activity? activity, ExecutionStatus status, long elapsedMs,
        string? agent = null, string? reason = null, string? errorCode = null)
    {
        activity?.SetTag("execution.status", status.ToString());
        activity?.SetTag("elapsed_ms", elapsedMs);
        activity?.SetTag("agent.id", agent);
        activity?.SetTag("routing.reason", reason);
        activity?.SetTag("error.code", errorCode);
        activity?.SetStatus(status == ExecutionStatus.Failed ? ActivityStatusCode.Error : ActivityStatusCode.Ok);
    }

    private static void SetUsage(Activity? activity, string prefix, ModelUsage? usage)
    {
        activity?.SetTag($"{prefix}.id", usage?.ModelId);
        activity?.SetTag($"{prefix}.input_tokens", usage?.InputTokens);
        activity?.SetTag($"{prefix}.output_tokens", usage?.OutputTokens);
    }

    // Model-written reasons can echo private input. Only content-free categories enter telemetry.
    private static string? Reason(RoutingDecision? decision) =>
        Reason(decision?.AgentId, decision?.RequiresClarification == true);

    private static string? Reason(string? agent, bool clarification) => clarification ? "Clarification needed" : agent switch
    {
        "General" => "General knowledge",
        "Architecture" => "Software design",
        "CSharp" => "C# implementation",
        _ => null
    };
}
