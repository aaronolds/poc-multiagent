using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Diagnostics;
using Orchestrator.Poc.Orchestration;

namespace Orchestrator.Poc.Evaluation;

public sealed record RoutingModelConfiguration(
    string Provider, string ModelId, int TimeoutSeconds, int MaxOutputTokens, int MaxRetries);

public sealed record RoutingCaseResult(
    string Id, string Category, string Expected, string Actual, bool Correct,
    string? ErrorCode, long ElapsedMs, ModelUsage? Usage);

public sealed record RoutingEvaluationReport
{
    public Guid RunId { get; init; } = Guid.NewGuid();
    public int DatasetVersion { get; init; } = RoutingDataset.Version;
    public required string DatasetSha256 { get; init; }
    public required RoutingModelConfiguration RouterConfiguration { get; init; }
    public required DateTimeOffset StartedAtUtc { get; init; }
    public required DateTimeOffset CompletedAtUtc { get; init; }
    public required IReadOnlyList<RoutingCaseResult> Cases { get; init; }
    public int Total => Cases.Count;
    public int Correct => Cases.Count(item => item.Correct);
    public int Failed => Cases.Count(item => item.Actual is "Failed" or "Cancelled" or "NotRun");
    public double AccuracyPercent => Total == 0 ? 0 : 100.0 * Correct / Total;
    public bool MeetsPocTarget => Total >= 30 && AccuracyPercent >= 90 && Failed == 0;
    public string Measure => "POC routing measure only; scripted results do not establish live model accuracy.";
}

public sealed class RoutingEvaluation(IntentRouter router, IOptions<ModelOptions> options)
{
    public async Task<RoutingEvaluationReport> RunAsync(RoutingDataset dataset, CancellationToken cancellationToken = default)
    {
        DateTimeOffset started = DateTimeOffset.UtcNow;
        var results = new List<RoutingCaseResult>();
        foreach (RoutingCase item in dataset.Cases)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                results.Add(new(item.Id, item.Category, item.Expected, "NotRun", false, "Cancelled", 0, null));
                continue;
            }

            var request = new ExecutionRequest
            {
                Source = InvocationSource.Interactive,
                Prompt = item.Prompt,
                Cancellation = cancellationToken
            };
            using var activity = ExecutionDiagnostics.Start(request, "routing.evaluate");
            long timestamp = Stopwatch.GetTimestamp();
            RoutingResult route = await router.RouteAsync(item.GetMessages(), cancellationToken);
            string actual = route.Decision is { } decision
                ? decision.RequiresClarification ? "ClarificationRequired" : decision.AgentId!
                : route.ErrorCode == "Cancelled" ? "Cancelled" : "Failed";
            long elapsed = (long)Stopwatch.GetElapsedTime(timestamp).TotalMilliseconds;
            ExecutionDiagnostics.SetOutcome(activity,
                route.Decision is null
                    ? route.ErrorCode == "Cancelled" ? ExecutionStatus.Cancelled : ExecutionStatus.Failed
                    : route.Decision.RequiresClarification ? ExecutionStatus.ClarificationRequired : ExecutionStatus.Completed,
                elapsed, route.Decision?.AgentId, errorCode: route.ErrorCode);
            results.Add(new(item.Id, item.Category, item.Expected, actual,
                string.Equals(item.Expected, actual, StringComparison.Ordinal), route.ErrorCode, elapsed, route.Usage));
        }

        ModelSettings settings = options.Value.Router!;
        return new RoutingEvaluationReport
        {
            DatasetSha256 = dataset.Sha256,
            RouterConfiguration = new(settings.Provider, settings.DeploymentName,
                settings.TimeoutSeconds, settings.MaxOutputTokens, settings.MaxRetries),
            StartedAtUtc = started,
            CompletedAtUtc = DateTimeOffset.UtcNow,
            Cases = results
        };
    }

    public static async Task WriteSummaryAsync(RoutingEvaluationReport report, TextWriter output)
    {
        await output.WriteLineAsync($"Router: {report.RouterConfiguration.Provider}/{report.RouterConfiguration.ModelId}");
        await output.WriteLineAsync($"Dataset v{report.DatasetVersion}, SHA-256: {report.DatasetSha256}");
        await output.WriteLineAsync("Case | Expected | Actual | Correct | Error");
        foreach (RoutingCaseResult item in report.Cases)
        {
            await output.WriteLineAsync($"{item.Id} | {item.Expected} | {item.Actual} | {item.Correct} | {item.ErrorCode ?? "-"}");
        }

        await output.WriteLineAsync(FormattableString.Invariant(
            $"Accuracy: {report.Correct}/{report.Total} ({report.AccuracyPercent:F2}%). Failures/unrun: {report.Failed}. POC target met: {report.MeetsPocTarget}."));
        await output.WriteLineAsync(report.Measure);
    }

    public static async Task<string> SaveAsync(RoutingEvaluationReport report, string directory)
    {
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, $"routing-{report.RunId:N}.json");
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await JsonSerializer.SerializeAsync(stream, report, new JsonSerializerOptions { WriteIndented = true });
        return path;
    }
}
