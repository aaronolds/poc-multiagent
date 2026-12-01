using System.Text.Json;
using System.Text.Json.Serialization;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Orchestration;

namespace Orchestrator.Poc.Scheduling;

public interface IScheduledResultStore
{
    Task<string> SaveAsync(ExecutionResult result, CancellationToken cancellationToken = default);
}

public sealed class ScheduledResultStore(string directoryPath) : IScheduledResultStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<string> SaveAsync(ExecutionResult result, CancellationToken cancellationToken = default)
    {
        if (result.Source != InvocationSource.Scheduled || result.RequestId == Guid.Empty ||
            !SchedulingOptionsValidator.IsValidJobId(result.JobId))
        {
            throw new ArgumentException("A scheduled result with valid job and request identifiers is required.", nameof(result));
        }

        Directory.CreateDirectory(directoryPath);
        string path = Path.Combine(directoryPath, $"{result.JobId}-{result.RequestId:N}.json");
        string temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 4096, useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, result, JsonOptions, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, path);
            return path;
        }
        finally
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Cleanup must not hide the original persistence failure.
            }
        }
    }
}
