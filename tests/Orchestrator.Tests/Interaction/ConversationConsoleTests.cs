using Orchestrator.Poc.Interaction;
using Orchestrator.Poc.Orchestration;

namespace Orchestrator.Tests.Interaction;

public sealed class ConversationConsoleTests
{
    [Fact]
    public async Task RunAsync_PreservesOneSessionAndContinuesAfterClarificationAndFailure()
    {
        int calls = 0;
        var orchestrator = new RecordingOrchestrator(request => Task.FromResult(++calls switch
        {
            1 => Result(request, ExecutionStatus.Completed, "First answer."),
            2 => Result(request, ExecutionStatus.ClarificationRequired, "Design or code?"),
            3 => Result(request, ExecutionStatus.Failed, "The model request failed."),
            _ => Result(request, ExecutionStatus.Completed, "Recovered answer.")
        }));
        using var input = new StringReader(" \n  First prompt.  \nAn ambiguous prompt.\nCode, please.\nTry again.\n/exit\nIgnored.\n");
        using var output = new StringWriter();
        using var error = new StringWriter();
        var console = new ConversationConsole(orchestrator, new SessionHistory());

        int exitCode = await console.RunAsync(input, output, error);

        Assert.Equal(0, exitCode);
        Assert.Equal(4, orchestrator.Requests.Count);
        Assert.Equal("  First prompt.  ", orchestrator.Requests[0].Prompt);
        Assert.All(orchestrator.Requests, request =>
        {
            Assert.Equal(InvocationSource.Interactive, request.Source);
            Assert.Equal(orchestrator.Requests[0].SessionId, request.SessionId);
            Assert.Empty(request.Context);
            Assert.Null(request.JobId);
        });
        Assert.Equal(4, orchestrator.Requests.Select(request => request.RequestId).Distinct().Count());
        Assert.Contains("Agent: General", output.ToString());
        Assert.Contains("First answer.", output.ToString());
        Assert.Contains("Clarification required: Design or code?", output.ToString());
        Assert.Contains("Recovered answer.", output.ToString());
        Assert.Contains("Failed: The model request failed.", error.ToString());
    }

    [Fact]
    public async Task RunAsync_ResetStartsANewSessionAndReleasesOnlyItsOwnHistory()
    {
        var history = new SessionHistory();
        Guid unrelatedSession = Guid.NewGuid();
        history.AppendExchange(unrelatedSession, "Unrelated prompt.", "Unrelated answer.");
        var orchestrator = new RecordingOrchestrator(request =>
        {
            Assert.Empty(history.GetContext(request.SessionId));
            history.AppendExchange(request.SessionId, request.Prompt, "Answer.");
            return Task.FromResult(Result(request, ExecutionStatus.Completed, "Answer."));
        });
        using var input = new StringReader("Old prompt.\n /RESET \nNew prompt.\n/exit\n");
        using var output = new StringWriter();
        using var error = new StringWriter();
        var console = new ConversationConsole(orchestrator, history);

        int exitCode = await console.RunAsync(input, output, error);

        Assert.Equal(0, exitCode);
        Assert.Equal(2, orchestrator.Requests.Count);
        Assert.NotEqual(orchestrator.Requests[0].SessionId, orchestrator.Requests[1].SessionId);
        Assert.All(orchestrator.Requests, request => Assert.Empty(history.GetContext(request.SessionId)));
        Assert.Equal(2, history.GetContext(unrelatedSession).Count);
        Assert.Contains("Previous history cleared.", output.ToString());
        Assert.Equal("", error.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" /EXIT \nIgnored.\n")]
    public async Task RunAsync_EndOfInputOrExitInvokesNoModel(string text)
    {
        var orchestrator = new RecordingOrchestrator();
        using var input = new StringReader(text);
        using var output = new StringWriter();
        using var error = new StringWriter();
        var console = new ConversationConsole(orchestrator, new SessionHistory());

        int exitCode = await console.RunAsync(input, output, error);

        Assert.Equal(0, exitCode);
        Assert.Empty(orchestrator.Requests);
        Assert.Equal("", error.ToString());
    }

    [Fact]
    public async Task RunAsync_ConfigurationFailureStopsInsteadOfRepeatingAnUnusableRequest()
    {
        var orchestrator = new RecordingOrchestrator(request => Task.FromResult(
            Result(request, ExecutionStatus.Failed, "The model configuration is invalid.") with
            {
                ErrorCode = "ConfigurationError"
            }));
        using var input = new StringReader("First prompt.\nDo not submit this.\n");
        using var output = new StringWriter();
        using var error = new StringWriter();
        var console = new ConversationConsole(orchestrator, new SessionHistory());

        int exitCode = await console.RunAsync(input, output, error);

        Assert.Equal(2, exitCode);
        Assert.Single(orchestrator.Requests);
        Assert.Contains("Failed: The model configuration is invalid.", error.ToString());
    }

    [Fact]
    public async Task RunAsync_CancellationDuringExecutionStopsTheConversationAndClearsHistory()
    {
        using var cancellation = new CancellationTokenSource();
        var history = new SessionHistory();
        var orchestrator = new RecordingOrchestrator(request =>
        {
            Assert.Equal(cancellation.Token, request.Cancellation);
            history.AppendExchange(request.SessionId, "Prior prompt.", "Prior answer.");
            cancellation.Cancel();
            return Task.FromResult(Result(request, ExecutionStatus.Cancelled, "The execution was canceled."));
        });
        using var input = new StringReader("A prompt.\nDo not submit this.\n");
        using var output = new StringWriter();
        using var error = new StringWriter();
        var console = new ConversationConsole(orchestrator, history);

        int exitCode = await console.RunAsync(input, output, error, cancellation.Token);

        Assert.Equal(1, exitCode);
        ExecutionRequest request = Assert.Single(orchestrator.Requests);
        Assert.Empty(history.GetContext(request.SessionId));
        Assert.Equal($"Cancelled: The execution was canceled.{Environment.NewLine}", error.ToString());
    }

    [Fact]
    public async Task RunAsync_CancellationInterruptsBlockedConsoleInput()
    {
        using var cancellation = new CancellationTokenSource();
        using var input = new BlockingReader();
        using var output = new StringWriter();
        using var error = new StringWriter();
        var orchestrator = new RecordingOrchestrator();
        var console = new ConversationConsole(orchestrator, new SessionHistory());
        Task<int> run = console.RunAsync(input, output, error, cancellation.Token);
        try
        {
            await input.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
            cancellation.Cancel();

            Assert.Equal(1, await run.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.Empty(orchestrator.Requests);
            Assert.Contains("The execution was canceled.", error.ToString());
        }
        finally
        {
            input.Release.TrySetResult(null);
            await input.Finished.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
    }

    private static ExecutionResult Result(ExecutionRequest request, ExecutionStatus status, string text)
    {
        return new ExecutionResult
        {
            RequestId = request.RequestId,
            Source = request.Source,
            SessionId = request.SessionId,
            RequestedAtUtc = request.RequestedAtUtc,
            Status = status,
            SelectedAgent = status == ExecutionStatus.Completed ? "General" : null,
            RoutingReason = status == ExecutionStatus.Completed ? "General question" : null,
            ResponseText = text,
            StartedAtUtc = DateTimeOffset.UtcNow,
            CompletedAtUtc = DateTimeOffset.UtcNow,
            ElapsedMs = 0
        };
    }

    private sealed class RecordingOrchestrator(
        Func<ExecutionRequest, Task<ExecutionResult>>? execute = null) : IExecutionOrchestrator
    {
        public List<ExecutionRequest> Requests { get; } = [];

        public Task<ExecutionResult> ExecuteAsync(ExecutionRequest request)
        {
            Requests.Add(request);
            return execute?.Invoke(request)
                ?? Task.FromResult(Result(request, ExecutionStatus.Completed, "An answer."));
        }
    }

    private sealed class BlockingReader : TextReader
    {
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<string?> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Finished { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override string? ReadLine()
        {
            Started.TrySetResult();
            try
            {
                return Release.Task.GetAwaiter().GetResult();
            }
            finally
            {
                Finished.TrySetResult();
            }
        }
    }
}
