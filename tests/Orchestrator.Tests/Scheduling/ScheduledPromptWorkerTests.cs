using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Channels;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Orchestrator.Poc.Agents;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Models;
using Orchestrator.Poc.Orchestration;
using Orchestrator.Poc.Scheduling;
using Orchestrator.Tests.TestSupport;

namespace Orchestrator.Tests.Scheduling;

public sealed class ScheduledPromptWorkerTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private const string SensitiveDetails = "private prompt https://private-endpoint/ credential-value";

    [Fact]
    public async Task Worker_IntervalsForwardExactPromptWithFreshEnvelopesAndIgnoreDisabledJobs()
    {
        var time = new SignalingTimeProvider();
        var orchestrator = new RecordingOrchestrator();
        var store = new RecordingStore();
        using var worker = Worker([
            Job(prompt: "  Write a C# example.\nKeep formatting.  "),
            Job("disabled", enabled: false, runOnStartup: true)
        ], orchestrator, store, time);

        await worker.StartAsync(default);
        try
        {
            await time.WaitForTimerAsync();
            Assert.Empty(orchestrator.Requests);
            time.Advance(TimeSpan.FromMinutes(1));
            ExecutionResult first = await store.NextAsync();
            ExecutionResult second = await AdvanceUntilCompletedAsync(time, store);

            Assert.Equal(ExecutionStatus.Completed, first.Status);
            Assert.Equal(ExecutionStatus.Completed, second.Status);
            Assert.Equal(2, orchestrator.Requests.Count);
            Assert.All(orchestrator.Requests, request =>
            {
                Assert.Equal(InvocationSource.Scheduled, request.Source);
                Assert.Equal("job", request.JobId);
                Assert.Equal("  Write a C# example.\nKeep formatting.  ", request.Prompt);
                Assert.Empty(request.Context);
                Assert.True(request.Cancellation.CanBeCanceled);
                Assert.NotEqual(Guid.Empty, request.RequestId);
                Assert.NotEqual(Guid.Empty, request.SessionId);
            });
            Assert.NotEqual(first.RequestId, second.RequestId);
            Assert.NotEqual(first.SessionId, second.SessionId);
            Assert.True(second.RequestedAtUtc - first.RequestedAtUtc >= TimeSpan.FromMinutes(1));
        }
        finally
        {
            await worker.StopAsync(default);
        }
    }

    [Fact]
    public async Task Worker_RunOnStartupIsOptionalAndRestartDoesNotCatchUp()
    {
        var time = new SignalingTimeProvider();
        var orchestrator = new RecordingOrchestrator();
        var store = new RecordingStore();
        using (var worker = Worker([Job(runOnStartup: true)], orchestrator, store, time))
        {
            await worker.StartAsync(default);
            await time.WaitForTimerAsync();
            Assert.Equal(ExecutionStatus.Completed, (await store.NextAsync()).Status);
            await worker.StopAsync(default);
        }

        time.Advance(TimeSpan.FromDays(7));
        using (var worker = Worker([Job()], orchestrator, store, time))
        {
            await worker.StartAsync(default);
            try
            {
                await time.WaitForTimerAsync();
                time.Advance(TimeSpan.FromSeconds(59));
                Assert.Single(orchestrator.Requests);
                time.Advance(TimeSpan.FromSeconds(1));
                await store.NextAsync();
                Assert.Equal(2, orchestrator.Requests.Count);
            }
            finally
            {
                await worker.StopAsync(default);
            }
        }
    }

    [Theory]
    [InlineData(ExecutionStatus.Completed)]
    [InlineData(ExecutionStatus.Failed)]
    [InlineData(ExecutionStatus.Cancelled)]
    public async Task Worker_SkipsOverlapsPerJobAndReleasesGuardAfterEveryTerminalOutcome(ExecutionStatus terminal)
    {
        var release = new TaskCompletionSource<ExecutionStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        var time = new SignalingTimeProvider();
        var store = new RecordingStore();
        int heldCalls = 0;
        int activeHeld = 0;
        var orchestrator = new RecordingOrchestrator(async request =>
        {
            if (request.JobId != "held")
            {
                return Result(request);
            }

            Assert.Equal(1, Interlocked.Increment(ref activeHeld));
            try
            {
                ExecutionStatus status = Interlocked.Increment(ref heldCalls) == 1
                    ? await release.Task.WaitAsync(request.Cancellation)
                    : ExecutionStatus.Completed;
                return Result(request, status);
            }
            finally
            {
                Interlocked.Decrement(ref activeHeld);
            }
        });
        using var worker = Worker([
            Job("held", runOnStartup: true),
            Job("unrelated")
        ], orchestrator, store, time);
        await worker.StartAsync(default);
        try
        {
            await time.WaitForTimerAsync();
            await time.WaitForTimerAsync();
            ExecutionRequest held = Assert.Single(orchestrator.Requests, request => request.JobId == "held");
            time.Advance(TimeSpan.FromMinutes(1));
            ExecutionResult[] tick = [await store.NextAsync(), await store.NextAsync()];
            ExecutionResult skipped = Assert.Single(tick, result => result.Status == ExecutionStatus.Skipped);
            Assert.Equal("held", skipped.JobId);
            Assert.NotEqual(held.RequestId, skipped.RequestId);
            Assert.NotEqual(held.SessionId, skipped.SessionId);
            Assert.Null(skipped.SelectedAgent);
            Assert.Contains(tick, result => result.JobId == "unrelated" && result.Status == ExecutionStatus.Completed);
            Assert.Equal(1, heldCalls);

            release.SetResult(terminal);
            Assert.Equal(terminal, (await store.NextAsync()).Status);
            using var deadline = new CancellationTokenSource(Deadline);
            ExecutionResult resumed;
            do
            {
                deadline.Token.ThrowIfCancellationRequested();
                time.Advance(TimeSpan.FromMinutes(1));
                ExecutionResult[] nextTick = [await store.NextAsync(), await store.NextAsync()];
                resumed = Assert.Single(nextTick, result => result.JobId == "held");
            } while (resumed.Status == ExecutionStatus.Skipped);

            Assert.Equal(ExecutionStatus.Completed, resumed.Status);
            Assert.Equal(2, heldCalls);
            Assert.Equal(0, activeHeld);
        }
        finally
        {
            release.TrySetResult(terminal);
            await worker.StopAsync(default);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Worker_ShutdownCancelsActiveWorkAndStillPersistsCancelledOutcome(bool throwsCancellation)
    {
        var time = new SignalingTimeProvider();
        var store = new RecordingStore();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var orchestrator = new RecordingOrchestrator(async request =>
        {
            entered.SetResult();
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, request.Cancellation);
            }
            catch (OperationCanceledException) when (!throwsCancellation)
            {
                return Result(request, ExecutionStatus.Cancelled);
            }

            return Result(request);
        });
        using var worker = Worker([Job(runOnStartup: true)], orchestrator, store, time);
        await worker.StartAsync(default);
        await entered.Task.WaitAsync(Deadline);

        await worker.StopAsync(default).WaitAsync(Deadline);

        ExecutionResult cancelled = await store.NextAsync();
        Assert.Equal(ExecutionStatus.Cancelled, cancelled.Status);
        Assert.All(store.CancellationStates, cancelledAtSave => Assert.False(cancelledAtSave));
        time.Advance(TimeSpan.FromDays(1));
        Assert.Single(orchestrator.Requests);
    }

    [Fact]
    public async Task Worker_ReportsSanitizedPersistenceFailureWithoutClaimingSavedAndContinuesNextInterval()
    {
        var time = new SignalingTimeProvider();
        var log = new RecordingLogger();
        int saves = 0;
        var store = new RecordingStore((_, _) => ++saves == 1
            ? Task.FromException<string>(new IOException(SensitiveDetails))
            : Task.FromResult("output/scheduled/result.json"));
        var orchestrator = new RecordingOrchestrator();
        using var worker = Worker([Job(runOnStartup: true)], orchestrator, store, time, log);
        await worker.StartAsync(default);
        try
        {
            await time.WaitForTimerAsync();
            string failedLog = await log.NextAsync();
            Assert.Contains("could not be saved", failedLog);
            Assert.DoesNotContain("Saved to", failedLog);
            Assert.DoesNotContain(SensitiveDetails, failedLog);
            Assert.DoesNotContain("private-endpoint", failedLog);

            await AdvanceUntilCompletedAsync(time, store);
            Assert.Contains("Saved to", await log.NextAsync());
            Assert.Equal(2, orchestrator.Requests.Count);
        }
        finally
        {
            await worker.StopAsync(default);
        }
    }

    [Fact]
    public async Task Worker_NormalizesUnexpectedExecutionFailureAndContinuesWithoutRetry()
    {
        var time = new SignalingTimeProvider();
        int calls = 0;
        var orchestrator = new RecordingOrchestrator(request => ++calls == 1
            ? Task.FromException<ExecutionResult>(new InvalidOperationException(SensitiveDetails))
            : Task.FromResult(Result(request)));
        var store = new RecordingStore();
        using var worker = Worker([Job(runOnStartup: true)], orchestrator, store, time);
        await worker.StartAsync(default);
        try
        {
            await time.WaitForTimerAsync();
            ExecutionResult failure = await store.NextAsync();
            Assert.Equal(ExecutionStatus.Failed, failure.Status);
            Assert.Equal("ExecutionFailure", failure.ErrorCode);
            Assert.DoesNotContain(SensitiveDetails, failure.ResponseText);
            Assert.Single(orchestrator.Requests);
            Assert.Equal(ExecutionStatus.Completed, (await AdvanceUntilCompletedAsync(time, store)).Status);
            Assert.Equal(2, orchestrator.Requests.Count);
        }
        finally
        {
            await worker.StopAsync(default);
        }
    }

    [Fact]
    public async Task Worker_BoundsShutdownPersistenceWhenTheStoreDoesNotFinish()
    {
        var time = new SignalingTimeProvider();
        var logger = new RecordingLogger();
        var saving = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var store = new RecordingStore(async (_, token) =>
        {
            saving.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return "Never saved.";
        });
        using var worker = Worker([Job(runOnStartup: true)], new RecordingOrchestrator(), store, time, logger);
        await worker.StartAsync(default);
        await saving.Task.WaitAsync(Deadline);

        await worker.StopAsync(default).WaitAsync(Deadline);

        string message = await logger.NextAsync();
        Assert.Contains("could not be saved", message);
        Assert.DoesNotContain("Saved to", message);
    }

    [Fact]
    public async Task HostedWorker_IntervalUsesRealOrchestrationAndSavesIsolatedResultsToDisk()
    {
        string root = Path.Combine(Path.GetTempPath(), $"orchestrator-scheduling-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var time = new SignalingTimeProvider();
        var logger = new RecordingLogger();
        using var router = new ScriptedChatClient();
        using var specialist = new ScriptedChatClient();
        var factory = new ScriptedAgentFactory(name => name == "Router" ? router : specialist);
        var history = new SessionHistory();
        Guid interactiveSession = Guid.NewGuid();
        history.AppendExchange(interactiveSession, "Private interactive prompt.", "Private interactive answer.");
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = root,
            Args = []
        });
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Scheduling:Jobs:0:JobId"] = "code-demo",
            ["Scheduling:Jobs:0:Enabled"] = "true",
            ["Scheduling:Jobs:0:Prompt"] = "  Write a C# consumer.\nUse async.  ",
            ["Scheduling:Jobs:0:IntervalMinutes"] = "0.001"
        });
        builder.Services.AddSingleton<TimeProvider>(time);
        builder.Services.AddSingleton<ILogger<ScheduledPromptWorker>>(logger);
        builder.Services.AddSingleton<IModelAgentFactory>(factory);
        builder.Services.AddSingleton<IOptions<ModelOptions>>(Options.Create(new ModelOptions
        {
            Router = new() { Endpoint = "https://offline.openai.azure.com/", DeploymentName = "router" },
            Specialist = new() { Endpoint = "https://offline.openai.azure.com/", DeploymentName = "specialist" }
        }));
        builder.Services.AddSingleton<AgentModelRequest>();
        builder.Services.AddSingleton<SpecialistRegistry>();
        builder.Services.AddSingleton<IntentRouter>();
        builder.Services.AddSingleton(history);
        builder.Services.AddSingleton<IExecutionOrchestrator, ExecutionOrchestrator>();
        builder.Services.AddScheduledPrompts();
        using IHost host = builder.Build();
        try
        {
            router.EnqueueResponse("""{"agentId":"CSharp","reason":"Code request","requiresClarification":false}""");
            specialist.EnqueueResponse("Complete answer.\n```csharp\nawait ConsumeAsync();\n```",
                new UsageDetails { InputTokenCount = 17, OutputTokenCount = 11 });
            await host.StartAsync();
            await time.WaitForTimerAsync();
            Assert.Empty(router.Requests);
            time.Advance(TimeSpan.FromMilliseconds(60));
            string notification = await logger.NextAsync();
            Assert.Contains("Saved to", notification);
            Assert.DoesNotContain("Write a C#", notification);
            Assert.DoesNotContain("Complete answer", notification);
            string directory = Path.Combine(root, "output", "scheduled");
            string firstPath = Assert.Single(Directory.GetFiles(directory, "*.json"));
            ExecutionResult completed = ReadResult(firstPath);
            Assert.Equal(ExecutionStatus.Completed, completed.Status);
            Assert.Equal(InvocationSource.Scheduled, completed.Source);
            Assert.Equal("code-demo", completed.JobId);
            Assert.Equal("CSharp", completed.SelectedAgent);
            Assert.Equal("Code request", completed.RoutingReason);
            Assert.Equal("Complete answer.\n```csharp\nawait ConsumeAsync();\n```", completed.ResponseText);
            Assert.Equal(17, completed.SpecialistUsage?.InputTokens);
            Assert.Equal(11, completed.SpecialistUsage?.OutputTokens);
            Assert.Equal($"code-demo-{completed.RequestId:N}.json", Path.GetFileName(firstPath));
            Assert.NotEqual(interactiveSession, completed.SessionId);

            router.EnqueueResponse("""{"agentId":null,"reason":"Which design?","requiresClarification":true}""");
            using var deadline = new CancellationTokenSource(Deadline);
            ExecutionResult? clarification;
            do
            {
                deadline.Token.ThrowIfCancellationRequested();
                time.Advance(TimeSpan.FromMilliseconds(60));
                await logger.NextAsync();
                clarification = Directory.GetFiles(directory, "*.json").Select(ReadResult)
                    .SingleOrDefault(result => result.Status == ExecutionStatus.ClarificationRequired);
            } while (clarification is null);
            Assert.Equal("Which design?", clarification.ResponseText);
            Assert.Null(clarification.SelectedAgent);
            Assert.NotEqual(completed.SessionId, clarification.SessionId);
            Assert.NotEqual(completed.RequestId, clarification.RequestId);
            Assert.Single(specialist.Requests);
            Assert.All(router.Requests.Concat(specialist.Requests), request =>
            {
                ChatMessage message = Assert.Single(request.Messages);
                Assert.Equal("  Write a C# consumer.\nUse async.  ", message.Text);
                Assert.Equal(ChatRole.User, message.Role);
            });
            Assert.Equal(2, history.GetContext(interactiveSession).Count);
            Assert.Empty(history.GetContext(completed.SessionId));
            Assert.Empty(history.GetContext(clarification.SessionId));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            await host.StopAsync();
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task HostedWorker_RejectsConflictingConfigurationBeforeAnyExecution()
    {
        var orchestrator = new RecordingOrchestrator();
        HostApplicationBuilder builder = Host.CreateApplicationBuilder([]);
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Scheduling:Jobs:0:JobId"] = "duplicate",
            ["Scheduling:Jobs:0:Prompt"] = "private prompt",
            ["Scheduling:Jobs:0:Enabled"] = "true",
            ["Scheduling:Jobs:0:RunOnStartup"] = "true",
            ["Scheduling:Jobs:1:JobId"] = "DUPLICATE",
            ["Scheduling:Jobs:1:Prompt"] = "Other prompt"
        });
        builder.Services.AddSingleton<IExecutionOrchestrator>(orchestrator);
        builder.Services.AddScheduledPrompts();
        using IHost host = builder.Build();

        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains("unique", exception.Message);
        Assert.DoesNotContain("private prompt", exception.Message);
        Assert.Empty(orchestrator.Requests);
    }

    [Theory]
    [InlineData("Enabled")]
    [InlineData("IntervalMinutes")]
    [InlineData("RunOnStartup")]
    public async Task HostedWorker_ReportsMalformedConfigurationWithoutLeakingTheInvalidValue(string property)
    {
        var orchestrator = new RecordingOrchestrator();
        HostApplicationBuilder builder = Host.CreateApplicationBuilder([]);
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Scheduling:Jobs:0:JobId"] = "job",
            ["Scheduling:Jobs:0:Prompt"] = "Configured prompt.",
            [$"Scheduling:Jobs:0:{property}"] = SensitiveDetails
        });
        builder.Services.AddSingleton<IExecutionOrchestrator>(orchestrator);
        builder.Services.AddScheduledPrompts();
        using IHost host = builder.Build();

        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains("Scheduling configuration", exception.Message);
        Assert.DoesNotContain(SensitiveDetails, exception.ToString());
        Assert.Empty(orchestrator.Requests);
    }

    private static ExecutionResult ReadResult(string path) => JsonSerializer.Deserialize<ExecutionResult>(
        File.ReadAllText(path), new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } })!;

    private static async Task<ExecutionResult> AdvanceUntilCompletedAsync(SignalingTimeProvider time, RecordingStore store)
    {
        using var deadline = new CancellationTokenSource(Deadline);
        ExecutionResult result;
        do
        {
            deadline.Token.ThrowIfCancellationRequested();
            time.Advance(TimeSpan.FromMinutes(1));
            result = await store.NextAsync();
            // A saved record is observable just before the occurrence task releases its overlap guard.
        } while (result.Status == ExecutionStatus.Skipped);

        return result;
    }

    private static ScheduledPromptWorker Worker(
        ScheduledJobOptions[] jobs, IExecutionOrchestrator orchestrator, IScheduledResultStore store,
        TimeProvider time, ILogger<ScheduledPromptWorker>? logger = null)
    {
        return new ScheduledPromptWorker(Options.Create(new SchedulingOptions { Jobs = [.. jobs] }),
            orchestrator, store, time, logger ?? new RecordingLogger());
    }

    private static ScheduledJobOptions Job(
        string id = "job", bool enabled = true, string prompt = SensitiveDetails, bool runOnStartup = false) => new()
    {
        JobId = id,
        Enabled = enabled,
        Prompt = prompt,
        IntervalMinutes = 1,
        RunOnStartup = runOnStartup
    };

    private static ExecutionResult Result(ExecutionRequest request, ExecutionStatus status = ExecutionStatus.Completed) => new()
    {
        RequestId = request.RequestId,
        Source = request.Source,
        SessionId = request.SessionId,
        JobId = request.JobId,
        RequestedAtUtc = request.RequestedAtUtc,
        Status = status,
        SelectedAgent = status == ExecutionStatus.Completed ? "CSharp" : null,
        ResponseText = status == ExecutionStatus.Completed ? "An answer." : "A controlled diagnostic.",
        StartedAtUtc = request.RequestedAtUtc,
        CompletedAtUtc = request.RequestedAtUtc,
        ElapsedMs = 0
    };

    private sealed class RecordingOrchestrator(
        Func<ExecutionRequest, Task<ExecutionResult>>? execute = null) : IExecutionOrchestrator
    {
        public ConcurrentQueue<ExecutionRequest> Requests { get; } = new();

        public Task<ExecutionResult> ExecuteAsync(ExecutionRequest request)
        {
            Requests.Enqueue(request);
            return execute?.Invoke(request) ?? Task.FromResult(Result(request));
        }
    }

    private sealed class RecordingStore(
        Func<ExecutionResult, CancellationToken, Task<string>>? save = null) : IScheduledResultStore
    {
        private readonly Channel<ExecutionResult> saved = Channel.CreateUnbounded<ExecutionResult>();
        public ConcurrentQueue<bool> CancellationStates { get; } = new();

        public async Task<string> SaveAsync(ExecutionResult result, CancellationToken cancellationToken = default)
        {
            CancellationStates.Enqueue(cancellationToken.IsCancellationRequested);
            string path = save is null ? "output/scheduled/result.json" : await save(result, cancellationToken);
            saved.Writer.TryWrite(result);
            return path;
        }

        public async Task<ExecutionResult> NextAsync() => await saved.Reader.ReadAsync().AsTask().WaitAsync(Deadline);
    }

    private sealed class RecordingLogger : ILogger<ScheduledPromptWorker>
    {
        private readonly Channel<string> messages = Channel.CreateUnbounded<string>();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => messages.Writer.TryWrite(formatter(state, exception));

        public async Task<string> NextAsync() => await messages.Reader.ReadAsync().AsTask().WaitAsync(Deadline);
    }

    private sealed class SignalingTimeProvider : TimeProvider
    {
        private readonly FakeTimeProvider fake = new();
        private readonly Channel<bool> timers = Channel.CreateUnbounded<bool>();

        public override DateTimeOffset GetUtcNow() => fake.GetUtcNow();
        public override long GetTimestamp() => fake.GetTimestamp();
        public override long TimestampFrequency => fake.TimestampFrequency;
        public void Advance(TimeSpan amount) => fake.Advance(amount);
        public async Task WaitForTimerAsync() => await timers.Reader.ReadAsync().AsTask().WaitAsync(Deadline);

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            ITimer timer = fake.CreateTimer(callback, state, dueTime, period);
            timers.Writer.TryWrite(true);
            return timer;
        }
    }
}
