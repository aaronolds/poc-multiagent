using System.Net;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Orchestrator.Poc.Agents;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Evaluation;
using Orchestrator.Poc.Models;
using Orchestrator.Poc.Orchestration;
using Orchestrator.Tests.TestSupport;

namespace Orchestrator.Tests.Evaluation;

public sealed class RoutingEvaluationTests
{
    private const string PrivateText = "private-prompt https://private-endpoint/ credential-value";
    private static string DatasetPath => Path.Combine(AppContext.BaseDirectory, "evaluations", "routing-cases.v1.jsonl");

    [Fact]
    public async Task VersionedDataset_ExecutesAllLabeledCasesWithSuppliedContextAndNoSpecialists()
    {
        RoutingDataset dataset = await RoutingDataset.LoadAsync(DatasetPath);
        using var fixture = new Fixture();
        Assert.True(dataset.Cases.Count >= 30);
        Assert.Equal(new[] { "Ambiguous", "Architecture", "CSharp", "General", "MixedIntent", "MultiTurn" },
            dataset.Cases.Select(item => item.Category).Distinct().Order());
        Assert.Contains(dataset.Cases, item => item.Context.Count >= 4);
        foreach (RoutingCase item in dataset.Cases)
        {
            fixture.Client.EnqueueResponse(Route(item.Expected));
        }

        RoutingEvaluationReport report = await fixture.Evaluation.RunAsync(dataset);

        Assert.Equal(dataset.Cases.Count, report.Total);
        Assert.Equal(report.Total, report.Correct);
        Assert.Equal(100, report.AccuracyPercent);
        Assert.Equal(0, report.Failed);
        Assert.True(report.MeetsPocTarget);
        Assert.Equal(dataset.Sha256, report.DatasetSha256);
        Assert.Equal(64, dataset.Sha256.Length);
        Assert.Equal(new RoutingModelConfiguration("AzureOpenAI", "router-model", 60, 127, 0), report.RouterConfiguration);
        Assert.Contains("scripted results do not establish live model accuracy", report.Measure);
        Assert.True(report.CompletedAtUtc >= report.StartedAtUtc);
        Assert.Equal(dataset.Cases.Count, fixture.Client.Requests.Count);
        Assert.Empty(fixture.Specialist.Requests);
        for (int index = 0; index < dataset.Cases.Count; index++)
        {
            RoutingCase item = dataset.Cases[index];
            ChatRequest request = fixture.Client.Requests[index];
            Assert.Equal(item.Context.Select(turn => turn.Text).Append(item.Prompt), request.Messages.Select(message => message.Text));
            Assert.Equal(item.Context.Select(turn => new ChatRole(turn.Role)).Append(ChatRole.User), request.Messages.Select(message => message.Role));
            Assert.Equal(item.Expected, report.Cases[index].Expected);
            Assert.Equal(item.Expected, report.Cases[index].Actual);
            Assert.Null(report.Cases[index].Usage?.InputTokens);
        }
    }

    [Fact]
    public async Task Runner_ReportsExpectedActualScoringAndFailuresWithoutSensitiveOutput()
    {
        using var fixture = new Fixture();
        fixture.Client.EnqueueResponse(Route("General"), new UsageDetails { InputTokenCount = 5, OutputTokenCount = 2 });
        fixture.Client.EnqueueResponse(Route("CSharp"));
        fixture.Client.EnqueueResponse(Route("Unknown"));
        fixture.Client.EnqueueResponse(Route("ClarificationRequired"));
        RoutingDataset dataset = SmallDataset();

        RoutingEvaluationReport report = await fixture.Evaluation.RunAsync(dataset);
        using var output = new StringWriter();
        await RoutingEvaluation.WriteSummaryAsync(report, output);
        string directory = Path.Combine(Path.GetTempPath(), $"routing-report-{Guid.NewGuid():N}");
        try
        {
            string path = await RoutingEvaluation.SaveAsync(report, directory);
            using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            Assert.Equal(50, document.RootElement.GetProperty("AccuracyPercent").GetDouble());
            Assert.Equal("router-model", document.RootElement.GetProperty("RouterConfiguration").GetProperty("ModelId").GetString());
            Assert.Equal(5, report.Cases[0].Usage?.InputTokens);
            Assert.Equal(2, report.Correct);
            Assert.Equal(1, report.Failed);
            Assert.False(report.MeetsPocTarget);
            Assert.Equal("InvalidRoute", report.Cases[2].ErrorCode);
            Assert.Equal("Failed", report.Cases[2].Actual);
            Assert.Contains("architecture | Architecture | CSharp | False", output.ToString());
            Assert.Contains("ambiguous | ClarificationRequired | ClarificationRequired | True", output.ToString());
            Assert.Contains("2/4 (50.00%)", output.ToString());
            Assert.DoesNotContain("credential-value", document.RootElement.GetRawText() + output);
            Assert.DoesNotContain("private-endpoint", document.RootElement.GetRawText() + output);
            Assert.DoesNotContain("private-prompt", document.RootElement.GetRawText() + output);
            Assert.Empty(fixture.Specialist.Requests);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Runner_RequiresNinetyPercentAcrossAtLeastThirtyCases()
    {
        using var fixture = new Fixture();
        RoutingCase item = SmallDataset().Cases[0];
        var dataset = new RoutingDataset("offline-test",
            Enumerable.Range(0, 30).Select(index => item with { Id = $"case-{index}" }).ToArray());
        foreach (bool passes in new[] { true, false })
        {
            for (int index = 0; index < 30; index++)
            {
                fixture.Client.EnqueueResponse(Route(index < (passes ? 27 : 26) ? "General" : "CSharp"));
            }

            RoutingEvaluationReport report = await fixture.Evaluation.RunAsync(dataset);

            Assert.Equal(passes, report.MeetsPocTarget);
            Assert.Equal(passes ? 27 : 26, report.Correct);
            Assert.Equal(0, report.Failed);
        }
    }

    [Fact]
    public async Task Runner_ContinuesAfterBoundedProviderFailureAndMalformedOutput()
    {
        using var fixture = new Fixture();
        fixture.Settings.Router!.MaxRetries = 1;
        fixture.Client.EnqueueFailure(new HttpRequestException(PrivateText, null, HttpStatusCode.TooManyRequests));
        fixture.Client.EnqueueFailure(new HttpRequestException(PrivateText, null, HttpStatusCode.TooManyRequests));
        fixture.Client.EnqueueResponse(PrivateText);
        fixture.Client.EnqueueResponse(PrivateText);
        fixture.Client.EnqueueResponse(Route("CSharp"));
        fixture.Client.EnqueueResponse(Route("ClarificationRequired"));

        RoutingEvaluationReport report = await fixture.Evaluation.RunAsync(SmallDataset());

        Assert.Equal(2, report.Correct);
        Assert.Equal(2, report.Failed);
        Assert.Equal("ProviderFailure", report.Cases[0].ErrorCode);
        Assert.Equal("InvalidRoute", report.Cases[1].ErrorCode);
        Assert.Equal(6, fixture.Client.Requests.Count);
        Assert.Equal(1, report.RouterConfiguration.MaxRetries);
        Assert.DoesNotContain(PrivateText, JsonSerializer.Serialize(report));
        Assert.Empty(fixture.Specialist.Requests);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Runner_CancellationDoesNotDropUnrunCasesOrInflateTheScore(bool beforeRun)
    {
        using var fixture = new Fixture();
        using var cancellation = new CancellationTokenSource();
        if (beforeRun)
        {
            cancellation.Cancel();
        }
        else
        {
            fixture.Client.Enqueue(token =>
            {
                cancellation.Cancel();
                return Task.FromCanceled<ChatResponse>(token);
            });
        }

        RoutingEvaluationReport report = await fixture.Evaluation.RunAsync(SmallDataset(), cancellation.Token);

        Assert.Equal(4, report.Total);
        Assert.Equal(4, report.Failed);
        Assert.Equal(0, report.Correct);
        Assert.Equal(0, report.AccuracyPercent);
        Assert.False(report.MeetsPocTarget);
        Assert.Equal(beforeRun ? "NotRun" : "Cancelled", report.Cases[0].Actual);
        Assert.All(report.Cases.Skip(1), item => Assert.Equal("NotRun", item.Actual));
        Assert.Equal(beforeRun ? 0 : 1, fixture.Client.Requests.Count);
        Assert.Empty(fixture.Specialist.Requests);
    }

    [Theory]
    [InlineData("json")]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("label")]
    [InlineData("role")]
    [InlineData("count")]
    public async Task Dataset_RejectsInvalidInputWithSanitizedErrors(string invalid)
    {
        RoutingCase item = SmallDataset().Cases[0];
        string line = JsonSerializer.Serialize(item, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        string[] lines = Enumerable.Range(0, 30)
            .Select(index => JsonSerializer.Serialize(item with { Id = $"case-{index}" }, new JsonSerializerOptions(JsonSerializerDefaults.Web))).ToArray();
        lines[0] = invalid switch
        {
            "json" => PrivateText,
            "missing" => """{"id":"private-prompt"}""",
            "duplicate" => lines[1],
            "label" => line.Replace("\"General\"", "\"Unknown\"", StringComparison.Ordinal),
            "role" => line[..^1] + ",\"context\":[{\"role\":\"system\",\"text\":\"" + PrivateText + "\"}]}",
            _ => line
        };
        string path = Path.Combine(Path.GetTempPath(), $"routing-dataset-{Guid.NewGuid():N}.jsonl");
        await File.WriteAllLinesAsync(path, invalid == "count" ? lines.Take(29) : lines);
        try
        {
            InvalidDataException exception = await Assert.ThrowsAsync<InvalidDataException>(() => RoutingDataset.LoadAsync(path));
            Assert.DoesNotContain("private-prompt", exception.ToString());
            Assert.DoesNotContain("credential-value", exception.ToString());
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static RoutingDataset SmallDataset() => new("offline-test", [
        new() { Id = "general", Category = "General", Prompt = PrivateText, Expected = "General" },
        new() { Id = "architecture", Category = "Architecture", Prompt = PrivateText, Expected = "Architecture" },
        new() { Id = "csharp", Category = "CSharp", Prompt = PrivateText, Expected = "CSharp" },
        new() { Id = "ambiguous", Category = "Ambiguous", Prompt = PrivateText, Expected = "ClarificationRequired" }
    ]);

    private static string Route(string expected) => JsonSerializer.Serialize(new
    {
        agentId = expected == "ClarificationRequired" ? null : expected,
        reason = PrivateText,
        requiresClarification = expected == "ClarificationRequired"
    });

    private sealed class Fixture : IDisposable
    {
        public ScriptedChatClient Client { get; } = new();
        public ScriptedChatClient Specialist { get; } = new();
        public ModelOptions Settings { get; } = new()
        {
            Router = new() { Endpoint = "https://private-endpoint/", DeploymentName = "router-model", MaxOutputTokens = 127 },
            Specialist = new() { Endpoint = "https://private-endpoint/", DeploymentName = "specialist-model" }
        };
        public RoutingEvaluation Evaluation { get; }

        public Fixture()
        {
            var options = Options.Create(Settings);
            var factory = new ScriptedAgentFactory(name => name == "Router" ? Client : Specialist);
            var modelRequest = new AgentModelRequest();
            var registry = new SpecialistRegistry(factory, options);
            Evaluation = new(new IntentRouter(factory, modelRequest, registry, options), options);
        }

        public void Dispose()
        {
            Client.Dispose();
            Specialist.Dispose();
        }
    }
}
