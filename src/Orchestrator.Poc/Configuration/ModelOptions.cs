namespace Orchestrator.Poc.Configuration;

public sealed class ModelOptions
{
    public const string SectionName = "Models";

    public ModelSettings? Router { get; set; }

    public ModelSettings Specialist { get; set; } = new();

    public IEnumerable<string> Validate()
    {
        IEnumerable<string> routerFailures = Router?.Validate(nameof(Router)) ?? [];
        return routerFailures.Concat(Specialist.Validate(nameof(Specialist)));
    }
}

public sealed class ModelSettings
{
    public string Provider { get; set; } = "AzureOpenAI";

    public string Endpoint { get; set; } = string.Empty;

    public string DeploymentName { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 60;

    public int MaxOutputTokens { get; set; } = 1024;

    public int MaxRetries { get; set; }

    public IEnumerable<string> Validate(string name)
    {
        if (!Enum.TryParse(Provider, ignoreCase: true, out ModelProvider provider) ||
            !Enum.IsDefined(provider))
        {
            yield return $"{name}.Provider must be AzureOpenAI or Foundry.";
        }

        if (!Uri.TryCreate(Endpoint, UriKind.Absolute, out Uri? endpoint) ||
            endpoint.Scheme != Uri.UriSchemeHttps)
        {
            yield return $"{name}.Endpoint must be an absolute HTTPS URL.";
        }

        if (string.IsNullOrWhiteSpace(DeploymentName))
        {
            yield return $"{name}.DeploymentName is required.";
        }

        if (TimeoutSeconds is < 1 or > 600)
        {
            yield return $"{name}.TimeoutSeconds must be between 1 and 600.";
        }

        if (MaxOutputTokens is < 1 or > 32768)
        {
            yield return $"{name}.MaxOutputTokens must be between 1 and 32768.";
        }

        if (MaxRetries is < 0 or > 5)
        {
            yield return $"{name}.MaxRetries must be between 0 and 5.";
        }
    }
}

public enum ModelProvider
{
    AzureOpenAI,
    Foundry
}
