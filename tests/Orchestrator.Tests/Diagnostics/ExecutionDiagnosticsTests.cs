using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenTelemetry;
using OpenTelemetry.Trace;
using Orchestrator.Poc.Agents;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Diagnostics;
using Orchestrator.Poc.Interaction;
using Orchestrator.Poc.Models;
using Orchestrator.Poc.Orchestration;
using Orchestrator.Poc.Scheduling;
using Orchestrator.Tests.TestSupport;

namespace Orchestrator.Tests.Diagnostics;

public sealed class ExecutionDiagnosticsTests
{
    private const string PrivateText = "private-prompt private-answer https://private-endpoint/ credential-value";

    [Theory]
    [InlineData(InvocationSource.Interactive)]
    [InlineData(InvocationSource.Scheduled)]
    public async Task EntryPoints_ExportCorrelatedMetadataWithoutModelWrittenContent(InvocationSource source)
    {
        using var fixture = new Fixture();
        fixture.Router.EnqueueResponse(Route("CSharp"),
            new UsageDetails { InputTokenCount = 13, OutputTokenCount = 5 });
        fixture.Specialist.EnqueueResponse(PrivateText, new UsageDetails { InputTokenCount = 21 });
        Guid requestId;

        if (source == InvocationSource.Interactive)
        {
            using var input = new StringReader($"{PrivateText}\n/exit\n");
            using var output = new StringWriter();
            using var error = new StringWriter();
            var console = new ConversationConsole(fixture.Orchestrator, fixture.History);
            Assert.Equal(0, await console.RunAsync(input, output, error));
            Assert.Contains(PrivateText, output.ToString());
            requestId = (Guid)fixture.Log.Entries.First(entry => entry.GetValueOrDefault("Stage") as string == "router")["RequestId"]!;
        }
        else
        {
            var store = new SignalingStore();
            using var worker = new ScheduledPromptWorker(Options.Create(new SchedulingOptions
            {
                Jobs = [new() { JobId = "diagnostics", Enabled = true, Prompt = PrivateText, IntervalMinutes = 1, RunOnStartup = true }]
            }), fixture.Orchestrator, store, TimeProvider.System, fixture.WorkerLog);
            await worker.StartAsync(default);
            await store.Saved.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await worker.StopAsync(default);
            requestId = store.Result!.RequestId;
        }

        Activity[] spans = fixture.Exporter.Spans.Where(span => span.GetTagItem("request.id") as string == requestId.ToString()).ToArray();
        Activity execution = Assert.Single(spans, span => span.OperationName == "execution");
        Activity router = Assert.Single(spans, span => span.OperationName == "router");
        Activity specialist = Assert.Single(spans, span => span.OperationName == "specialist");
        Assert.Equal(execution.SpanId, router.ParentSpanId);
        Assert.Equal(execution.SpanId, specialist.ParentSpanId);
        Assert.All(spans, span =>
        {
            Assert.Equal(execution.TraceId, span.TraceId);
            Assert.Equal(source.ToString(), span.GetTagItem("invocation.source"));
            Assert.Equal(source == InvocationSource.Scheduled ? "diagnostics" : null, span.GetTagItem("job.id"));
            Assert.NotNull(span.GetTagItem("execution.status"));
            Assert.IsType<long>(span.GetTagItem("elapsed_ms"));
            Assert.DoesNotContain(PrivateText, string.Join(" ", span.TagObjects.Select(tag => tag.Value)));
            Assert.DoesNotContain("credential-value", string.Join(" ", span.TagObjects.Select(tag => tag.Value)));
        });
        Assert.Equal("router-model", router.GetTagItem("model.id"));
        Assert.Equal(13L, router.GetTagItem("model.input_tokens"));
        Assert.Equal(5L, execution.GetTagItem("router.output_tokens"));
        Assert.Equal("specialist-model", specialist.GetTagItem("model.id"));
        Assert.Equal(21L, execution.GetTagItem("specialist.input_tokens"));
        Assert.Null(specialist.GetTagItem("model.output_tokens"));
        Assert.Null(execution.GetTagItem("specialist.output_tokens"));
        Assert.Equal("C# implementation", router.GetTagItem("routing.reason"));
        Assert.Equal("CSharp", execution.GetTagItem("agent.id"));
        Assert.IsType<long>(execution.GetTagItem("router.elapsed_ms"));
        Assert.IsType<long>(execution.GetTagItem("specialist.elapsed_ms"));
        Assert.Equal(ActivityStatusCode.Ok, execution.Status);

        Assert.Equal(3, fixture.Log.Entries.Count);
        Assert.All(fixture.Log.Entries.Concat(fixture.WorkerLog.Entries), entry =>
        {
            Assert.Equal(requestId, entry["RequestId"]);
            Assert.Equal(source, entry["Source"]);
            Assert.DoesNotContain("credential-value", string.Join(" ", entry.Values));
            Assert.DoesNotContain("private-prompt", string.Join(" ", entry.Values));
            Assert.DoesNotContain("private-answer", string.Join(" ", entry.Values));
        });
        Dictionary<string, object?> routerLog = Assert.Single(fixture.Log.Entries, entry => entry.GetValueOrDefault("Stage") as string == "router");
        Assert.Equal(13L, routerLog["InputTokens"]);
        Dictionary<string, object?> specialistLog = Assert.Single(fixture.Log.Entries, entry => entry.GetValueOrDefault("Stage") as string == "specialist");
        Assert.Null(specialistLog["OutputTokens"]);
        if (source == InvocationSource.Scheduled)
        {
            Activity scheduled = Assert.Single(spans, span => span.OperationName == "scheduled");
            Assert.Equal(scheduled.SpanId, execution.ParentSpanId);
            Assert.Contains(spans, span => span.OperationName == "scheduled.persist");
        }
    }

    [Theory]
    [InlineData("invalid", "InvalidRoute", ExecutionStatus.Failed, 0)]
    [InlineData("provider", "ProviderFailure", ExecutionStatus.Failed, 1)]
    [InlineData("timeout", "ModelTimeout", ExecutionStatus.Failed, 1)]
    [InlineData("cancelled", "Cancelled", ExecutionStatus.Cancelled, 1)]
    [InlineData("clarification", null, ExecutionStatus.ClarificationRequired, 0)]
    public async Task Diagnostics_DescribeControlledFailuresAndClarificationWithoutLeakingDetails(
        string scenario, string? code, ExecutionStatus status, int specialistCalls)
    {
        using var fixture = new Fixture();
        using var cancellation = new CancellationTokenSource();
        if (scenario == "invalid")
        {
            fixture.Router.EnqueueResponse("malformed " + PrivateText);
            fixture.Router.EnqueueResponse(Route("Shell"));
        }
        else if (scenario == "clarification")
        {
            fixture.Router.EnqueueResponse(Route(null));
        }
        else
        {
            fixture.Router.EnqueueResponse(Route("CSharp"));
            if (scenario == "provider")
            {
                fixture.Specialist.EnqueueFailure(new HttpRequestException(PrivateText, null, HttpStatusCode.ServiceUnavailable));
            }
            else if (scenario == "timeout")
            {
                fixture.Specialist.EnqueueFailure(new TimeoutException(PrivateText));
            }
            else
            {
                fixture.Specialist.Enqueue(token =>
                {
                    cancellation.Cancel();
                    return Task.FromCanceled<ChatResponse>(token);
                });
            }
        }
        var request = new ExecutionRequest { Source = InvocationSource.Interactive, Prompt = PrivateText, Cancellation = cancellation.Token };

        ExecutionResult result = await fixture.Orchestrator.ExecuteAsync(request);

        Assert.Equal(status, result.Status);
        Assert.Equal(code, result.ErrorCode);
        Assert.Equal(specialistCalls, fixture.Specialist.Requests.Count);
        Activity[] spans = fixture.Exporter.Spans.Where(span => span.GetTagItem("request.id") as string == request.RequestId.ToString()).ToArray();
        Activity execution = Assert.Single(spans, span => span.OperationName == "execution");
        Assert.Equal(status.ToString(), execution.GetTagItem("execution.status"));
        Assert.Equal(code, execution.GetTagItem("error.code"));
        Assert.Equal(status == ExecutionStatus.Failed ? ActivityStatusCode.Error : ActivityStatusCode.Ok, execution.Status);
        Assert.All(spans, span => Assert.DoesNotContain("credential-value", string.Join(" ", span.TagObjects.Select(tag => tag.Value))));
        Assert.All(fixture.Log.Entries, entry => Assert.DoesNotContain("credential-value", string.Join(" ", entry.Values)));
        Assert.All(fixture.Log.Exceptions, Assert.Null);
        Assert.Null(result.RouterUsage?.InputTokens);
        Assert.Null(execution.GetTagItem("router.input_tokens"));
        if (specialistCalls == 0)
        {
            Assert.DoesNotContain(spans, span => span.OperationName == "specialist");
            Assert.Null(result.SpecialistElapsedMs);
        }
    }

    [Fact]
    public async Task ScheduledPersistenceFailure_HasACorrelatedSanitizedErrorSpanAndLog()
    {
        using var fixture = new Fixture();
        fixture.Router.EnqueueResponse(Route("CSharp"));
        fixture.Specialist.EnqueueResponse(PrivateText);
        var store = new SignalingStore(fail: true);
        using var worker = new ScheduledPromptWorker(Options.Create(new SchedulingOptions
        {
            Jobs = [new() { JobId = "diagnostics", Enabled = true, Prompt = PrivateText, IntervalMinutes = 1, RunOnStartup = true }]
        }), fixture.Orchestrator, store, TimeProvider.System, fixture.WorkerLog);

        await worker.StartAsync(default);
        await store.Saved.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await worker.StopAsync(default);

        Guid requestId = store.Result!.RequestId;
        Activity span = Assert.Single(fixture.Exporter.Spans, activity =>
            activity.OperationName == "scheduled.persist" && activity.GetTagItem("request.id") as string == requestId.ToString());
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.Equal("PersistenceFailure", span.GetTagItem("error.code"));
        Dictionary<string, object?> entry = Assert.Single(fixture.WorkerLog.Entries);
        Assert.Equal(requestId, entry["RequestId"]);
        Assert.Equal(InvocationSource.Scheduled, entry["Source"]);
        Assert.Equal("PersistenceFailure", entry["ErrorCode"]);
        Assert.Contains("could not be saved", entry["{OriginalFormat}"] as string);
        Assert.DoesNotContain("credential-value", string.Join(" ", entry.Values));
        Assert.DoesNotContain("credential-value", string.Join(" ", span.TagObjects.Select(tag => tag.Value)));
        Assert.All(fixture.WorkerLog.Exceptions, Assert.Null);
    }

    private static string Route(string? agent) =>
        JsonSerializer.Serialize(new { agentId = agent, reason = PrivateText, requiresClarification = agent is null });

    private sealed class Fixture : IDisposable
    {
        public ScriptedChatClient Router { get; } = new();
        public ScriptedChatClient Specialist { get; } = new();
        public CapturingLogger<ExecutionDiagnostics> Log { get; } = new();
        public CapturingLogger<ScheduledPromptWorker> WorkerLog { get; } = new();
        public CapturingExporter Exporter { get; } = new();
        public SessionHistory History { get; } = new();
        public ExecutionOrchestrator Orchestrator { get; }
        private readonly TracerProvider provider;

        public Fixture()
        {
            provider = Sdk.CreateTracerProviderBuilder().AddSource(ExecutionDiagnostics.SourceName)
                .AddProcessor(new SimpleActivityExportProcessor(Exporter)).Build();
            var settings = Options.Create(new ModelOptions
            {
                Router = new() { Endpoint = "https://private-endpoint/", DeploymentName = "router-model" },
                Specialist = new() { Endpoint = "https://private-endpoint/", DeploymentName = "specialist-model" }
            });
            var factory = new ScriptedAgentFactory(name => name == "Router" ? Router : Specialist);
            var modelRequest = new AgentModelRequest();
            var registry = new SpecialistRegistry(factory, settings);
            var router = new IntentRouter(factory, modelRequest, registry, settings);
            Orchestrator = new(router, registry, modelRequest, settings, History, new ExecutionDiagnostics(Log));
        }

        public void Dispose()
        {
            provider.Dispose();
            Router.Dispose();
            Specialist.Dispose();
        }
    }

    private sealed class CapturingExporter : BaseExporter<Activity>
    {
        public ConcurrentQueue<Activity> Spans { get; } = new();
        public override ExportResult Export(in Batch<Activity> batch)
        {
            foreach (Activity span in batch)
            {
                Spans.Enqueue(span);
            }
            return ExportResult.Success;
        }
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public ConcurrentQueue<Dictionary<string, object?>> Entries { get; } = new();
        public ConcurrentQueue<Exception?> Exceptions { get; } = new();
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Enqueue(((IEnumerable<KeyValuePair<string, object?>>)(object)state!)
                .ToDictionary(item => item.Key, item => item.Value));
            Exceptions.Enqueue(exception);
        }
    }

    private sealed class SignalingStore(bool fail = false) : IScheduledResultStore
    {
        public TaskCompletionSource Saved { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public ExecutionResult? Result { get; private set; }
        public Task<string> SaveAsync(ExecutionResult result, CancellationToken cancellationToken)
        {
            Result = result;
            Saved.TrySetResult();
            return fail
                ? Task.FromException<string>(new IOException(PrivateText))
                : Task.FromResult("output/scheduled/diagnostics.json");
        }
    }
}
