using System.Collections.Concurrent;
using Microsoft.Extensions.AI;

namespace Orchestrator.Tests.TestSupport;

public sealed class ScriptedChatClient : IChatClient
{
    private readonly ConcurrentQueue<Func<CancellationToken, Task<ChatResponse>>> steps = new();
    private readonly ConcurrentQueue<ChatRequest> requests = new();

    public IReadOnlyList<ChatRequest> Requests => requests.ToArray();

    public void EnqueueResponse(string text, UsageDetails? usage = null)
    {
        steps.Enqueue(_ => Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, text)) { Usage = usage }));
    }

    public void EnqueueFailure(Exception exception)
    {
        steps.Enqueue(_ => Task.FromException<ChatResponse>(exception));
    }

    public void Enqueue(Func<CancellationToken, Task<ChatResponse>> step)
    {
        steps.Enqueue(step);
    }

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        requests.Enqueue(new ChatRequest(
            messages.Select(message => message.Clone()).ToArray(),
            options?.Clone(),
            cancellationToken));
        if (!steps.TryDequeue(out var step))
        {
            throw new InvalidOperationException("No scripted model response remains.");
        }

        return step(cancellationToken);
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("These offline tests use non-streaming requests.");
    }

    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        return serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;
    }

    public void Dispose()
    {
    }
}

public sealed record ChatRequest(
    IReadOnlyList<ChatMessage> Messages,
    ChatOptions? Options,
    CancellationToken CancellationToken);
