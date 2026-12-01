using Microsoft.Extensions.AI;

namespace Orchestrator.Poc.Orchestration;

public enum InvocationSource
{
    Interactive,
    Scheduled
}

public enum ExecutionStatus
{
    Completed,
    ClarificationRequired,
    Failed,
    Cancelled,
    Skipped
}

public sealed record ExecutionRequest
{
    public Guid RequestId { get; init; } = Guid.NewGuid();
    public required InvocationSource Source { get; init; }
    public required string Prompt { get; init; }
    public Guid SessionId { get; init; } = Guid.NewGuid();
    public string? JobId { get; init; }
    public DateTimeOffset RequestedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public CancellationToken Cancellation { get; init; }
    public IReadOnlyList<ChatMessage> Context { get; init; } = [];
}

public sealed record RoutingDecision(string? AgentId, string Reason, bool RequiresClarification);

public sealed record ModelUsage(string ModelId, long? InputTokens = null, long? OutputTokens = null)
{
    public ModelUsage Add(ModelUsage other)
    {
        return this with
        {
            InputTokens = InputTokens + other.InputTokens,
            OutputTokens = OutputTokens + other.OutputTokens
        };
    }
}

public sealed record ExecutionResult
{
    public required Guid RequestId { get; init; }
    public required InvocationSource Source { get; init; }
    public required Guid SessionId { get; init; }
    public string? JobId { get; init; }
    public required DateTimeOffset RequestedAtUtc { get; init; }
    public string? SelectedAgent { get; init; }
    public string? RoutingReason { get; init; }
    public required ExecutionStatus Status { get; init; }
    public required string ResponseText { get; init; }
    public required DateTimeOffset StartedAtUtc { get; init; }
    public required DateTimeOffset CompletedAtUtc { get; init; }
    public required long ElapsedMs { get; init; }
    public long? RouterElapsedMs { get; init; }
    public long? SpecialistElapsedMs { get; init; }
    public ModelUsage? RouterUsage { get; init; }
    public ModelUsage? SpecialistUsage { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
}

public interface IExecutionOrchestrator
{
    Task<ExecutionResult> ExecuteAsync(ExecutionRequest request);
}
