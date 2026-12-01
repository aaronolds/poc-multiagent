using Orchestrator.Poc.Configuration;

namespace Orchestrator.Tests.Configuration;

public sealed class SchedulingOptionsValidatorTests
{
    [Theory]
    [InlineData("", "Prompt", 1, "JobId")]
    [InlineData("../escape", "Prompt", 1, "JobId")]
    [InlineData("job/name", "Prompt", 1, "JobId")]
    [InlineData("job\\name", "Prompt", 1, "JobId")]
    [InlineData("-job", "Prompt", 1, "JobId")]
    [InlineData("job name", "Prompt", 1, "JobId")]
    [InlineData("job", " ", 1, "Prompt")]
    [InlineData("job", "private prompt", 0, "IntervalMinutes")]
    [InlineData("job", "private prompt", -1, "IntervalMinutes")]
    [InlineData("job", "private prompt", double.NaN, "IntervalMinutes")]
    [InlineData("job", "private prompt", double.PositiveInfinity, "IntervalMinutes")]
    [InlineData("job", "private prompt", 0.000001, "IntervalMinutes")]
    [InlineData("job", "private prompt", 100000, "IntervalMinutes")]
    public void Validate_RejectsInvalidJobsWithoutEchoingPrompt(
        string id, string prompt, double interval, string property)
    {
        var options = new SchedulingOptions
        {
            Jobs = [new() { JobId = id, Prompt = prompt, IntervalMinutes = interval }]
        };

        var result = new SchedulingOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains($"Scheduling.Jobs[0].{property}", result.FailureMessage);
        Assert.DoesNotContain("private prompt", result.FailureMessage);
    }

    [Fact]
    public void Validate_RejectsConflictingIdentifiersEvenForDisabledJobs()
    {
        var options = new SchedulingOptions
        {
            Jobs = [
                new() { JobId = "job", Enabled = true, Prompt = "First." },
                new() { JobId = "JOB", Enabled = false, Prompt = "Second." }
            ]
        };

        var result = new SchedulingOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains("unique", result.FailureMessage);
    }

    [Fact]
    public void Validate_RejectsNullJobsAndOverlongIdentifiers()
    {
        var validator = new SchedulingOptionsValidator();

        Assert.True(validator.Validate(null, new SchedulingOptions { Jobs = null! }).Failed);
        Assert.True(validator.Validate(null, new SchedulingOptions { Jobs = [null!] }).Failed);
        Assert.True(validator.Validate(null, new SchedulingOptions
        {
            Jobs = [new() { JobId = new string('a', 65), Prompt = "Prompt" }]
        }).Failed);
    }
}
