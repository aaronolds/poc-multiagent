using Microsoft.Extensions.Options;

namespace Orchestrator.Poc.Configuration;

public sealed class SchedulingOptionsValidator : IValidateOptions<SchedulingOptions>
{
    public ValidateOptionsResult Validate(string? name, SchedulingOptions options)
    {
        if (options.Jobs is null)
        {
            return ValidateOptionsResult.Fail("Scheduling.Jobs must be a list of jobs.");
        }

        var failures = new List<string>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < options.Jobs.Count; index++)
        {
            ScheduledJobOptions? job = options.Jobs[index];
            string prefix = $"Scheduling.Jobs[{index}]";
            if (job is null)
            {
                failures.Add($"{prefix} must be a job definition.");
                continue;
            }

            if (!IsValidJobId(job.JobId))
            {
                failures.Add($"{prefix}.JobId must contain 1-64 ASCII letters, digits, hyphens or underscores, starting with a letter or digit.");
            }
            else if (!ids.Add(job.JobId))
            {
                failures.Add($"{prefix}.JobId must be unique (case-insensitive).");
            }

            if (string.IsNullOrWhiteSpace(job.Prompt))
            {
                failures.Add($"{prefix}.Prompt must be non-empty.");
            }

            if (!double.IsFinite(job.IntervalMinutes) ||
                job.IntervalMinutes < 1.0 / 60000 ||
                job.IntervalMinutes > (uint.MaxValue - 1.0) / 60000)
            {
                failures.Add($"{prefix}.IntervalMinutes must represent a finite positive interval between 1 ms and 4294967294 ms.");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    internal static bool IsValidJobId(string? value)
    {
        return value is { Length: >= 1 and <= 64 } && char.IsAsciiLetterOrDigit(value[0]) &&
            value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
    }
}
