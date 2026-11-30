using Orchestrator.Poc.Orchestration;

namespace Orchestrator.Poc.Interaction;

public sealed class ConversationConsole(IExecutionOrchestrator orchestrator, SessionHistory history)
{
    public async Task<int> RunAsync(
        TextReader input,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken = default)
    {
        Guid sessionId = Guid.NewGuid();
        await output.WriteLineAsync("Enter a prompt. /reset starts a new session; /exit quits.");

        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await output.WriteAsync("Prompt: ");
                // Console input can block synchronously; allow shutdown without waiting for another line.
                string? prompt = await Task.Run(input.ReadLine, cancellationToken).WaitAsync(cancellationToken);
                if (prompt is null || string.Equals(prompt.Trim(), "/exit", StringComparison.OrdinalIgnoreCase))
                {
                    return 0;
                }

                if (string.IsNullOrWhiteSpace(prompt))
                {
                    continue;
                }

                if (string.Equals(prompt.Trim(), "/reset", StringComparison.OrdinalIgnoreCase))
                {
                    history.Reset(sessionId);
                    sessionId = Guid.NewGuid();
                    await output.WriteLineAsync("Started a new session. Previous history cleared.");
                    continue;
                }

                ExecutionResult result = await orchestrator.ExecuteAsync(new ExecutionRequest
                {
                    Source = InvocationSource.Interactive,
                    Prompt = prompt,
                    SessionId = sessionId,
                    Cancellation = cancellationToken
                });
                if (result.Status == ExecutionStatus.Completed)
                {
                    await output.WriteLineAsync($"Agent: {result.SelectedAgent} ({result.RoutingReason})");
                    await output.WriteLineAsync(result.ResponseText);
                }
                else if (result.Status == ExecutionStatus.ClarificationRequired)
                {
                    await output.WriteLineAsync($"Clarification required: {result.ResponseText}");
                }
                else
                {
                    await error.WriteLineAsync($"{result.Status}: {result.ResponseText}");
                }

                if (result.ErrorCode == "ConfigurationError")
                {
                    return 2;
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    return 1;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await error.WriteLineAsync("The execution was canceled.");
            return 1;
        }
        finally
        {
            history.Reset(sessionId);
        }
    }
}
