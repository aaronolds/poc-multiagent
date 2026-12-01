namespace Orchestrator.Poc.Configuration;

public sealed class SchedulingOptions
{
    public const string SectionName = "Scheduling";

    public List<ScheduledJobOptions> Jobs { get; set; } = [];
}

public sealed class ScheduledJobOptions
{
    public string JobId { get; set; } = string.Empty;
    public bool Enabled { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public double IntervalMinutes { get; set; } = 5;
    public bool RunOnStartup { get; set; }
}
