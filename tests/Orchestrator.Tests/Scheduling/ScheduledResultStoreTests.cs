using System.Text.Json;
using System.Text.Json.Serialization;
using Orchestrator.Poc.Orchestration;
using Orchestrator.Poc.Scheduling;

namespace Orchestrator.Tests.Scheduling;

public sealed class ScheduledResultStoreTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), $"orchestrator-results-{Guid.NewGuid():N}");

    [Theory]
    [InlineData(ExecutionStatus.Completed)]
    [InlineData(ExecutionStatus.Failed)]
    [InlineData(ExecutionStatus.Cancelled)]
    [InlineData(ExecutionStatus.Skipped)]
    [InlineData(ExecutionStatus.ClarificationRequired)]
    public async Task SaveAsync_PreservesCompleteOutcomeAndNeverOverwritesAnExistingRecord(ExecutionStatus status)
    {
        var store = new ScheduledResultStore(root);
        var result = new ExecutionResult
        {
            RequestId = Guid.NewGuid(),
            Source = InvocationSource.Scheduled,
            SessionId = Guid.NewGuid(),
            JobId = "code-demo",
            RequestedAtUtc = DateTimeOffset.UtcNow.AddSeconds(-3),
            Status = status,
            SelectedAgent = status == ExecutionStatus.Completed ? "CSharp" : null,
            RoutingReason = "Routing decision.",
            ResponseText = "Full answer or diagnostic.\n```csharp\nawait WorkAsync();\n```",
            StartedAtUtc = DateTimeOffset.UtcNow.AddSeconds(-2),
            CompletedAtUtc = DateTimeOffset.UtcNow,
            ElapsedMs = 2000,
            RouterUsage = new("router", 12, 4),
            SpecialistUsage = status == ExecutionStatus.Completed ? new("specialist", 24, 16) : null,
            ErrorCode = status == ExecutionStatus.Failed ? "ProviderFailure" : null,
            ErrorMessage = status == ExecutionStatus.Failed ? "The model request failed." : null
        };

        string path = await store.SaveAsync(result);

        Assert.Equal(Path.Combine(root, $"code-demo-{result.RequestId:N}.json"), path);
        string json = await File.ReadAllTextAsync(path);
        Assert.Contains($"\"Status\": \"{status}\"", json);
        Assert.Equal(result, JsonSerializer.Deserialize<ExecutionResult>(json,
            new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } }));
        await Assert.ThrowsAsync<IOException>(() => store.SaveAsync(result with { ResponseText = "Do not replace." }));
        Assert.Equal(json, await File.ReadAllTextAsync(path));
        Assert.Single(Directory.GetFiles(root));
    }

    [Theory]
    [InlineData("../escape")]
    [InlineData("job/nested")]
    [InlineData("job\\nested")]
    [InlineData("")]
    public async Task SaveAsync_RejectsUnsafeIdentifiersBeforeCreatingAnyFiles(string jobId)
    {
        var store = new ScheduledResultStore(root);

        await Assert.ThrowsAsync<ArgumentException>(() => store.SaveAsync(Result(jobId)));

        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public async Task SaveAsync_ReportsUnwritableDestinationAndCancelledWritesWithoutLeavingRecords()
    {
        Directory.CreateDirectory(root);
        string blocked = Path.Combine(root, "not-a-directory");
        await File.WriteAllTextAsync(blocked, "Keep this file.");
        var store = new ScheduledResultStore(blocked);

        await Assert.ThrowsAnyAsync<IOException>(() => store.SaveAsync(Result("job")));

        Assert.Equal("Keep this file.", await File.ReadAllTextAsync(blocked));
        string cancelledDirectory = Path.Combine(root, "cancelled");
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new ScheduledResultStore(cancelledDirectory).SaveAsync(Result("job"), cancellation.Token));
        Assert.Empty(Directory.GetFiles(cancelledDirectory));
    }

    private static ExecutionResult Result(string jobId) => new()
    {
        RequestId = Guid.NewGuid(),
        Source = InvocationSource.Scheduled,
        SessionId = Guid.NewGuid(),
        JobId = jobId,
        RequestedAtUtc = DateTimeOffset.UtcNow,
        Status = ExecutionStatus.Completed,
        ResponseText = "An answer.",
        StartedAtUtc = DateTimeOffset.UtcNow,
        CompletedAtUtc = DateTimeOffset.UtcNow,
        ElapsedMs = 0
    };

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
