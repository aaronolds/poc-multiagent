using Microsoft.Extensions.Options;
using Orchestrator.Poc.Configuration;

namespace Orchestrator.Tests.Configuration;

public sealed class ModelOptionsValidatorTests
{
    private readonly ModelOptionsValidator validator = new();

    [Fact]
    public void Validate_AcceptsIndependentlyConfiguredProviders()
    {
        ModelOptions options = ValidOptions();
        ModelSettings router = options.Router ?? throw new InvalidOperationException();
        router.Provider = "Foundry";
        router.Endpoint = "https://example.services.ai.azure.com/api/projects/sample";

        ValidateOptionsResult result = validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_AllowsSpecialistOnlyConfigurationForDirectRequest()
    {
        ModelOptions options = new()
        {
            Specialist = ValidModelSettings("specialist")
        };

        ValidateOptionsResult result = validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_RejectsInvalidEndpointAndExecutionLimits()
    {
        ModelOptions options = ValidOptions();
        options.Specialist.Endpoint = "http://example.openai.azure.com";
        options.Specialist.MaxOutputTokens = 0;
        options.Specialist.MaxRetries = 6;

        ValidateOptionsResult result = validator.Validate(null, options);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Failures!, failure => failure.Contains("Specialist.Endpoint"));
        Assert.Contains(result.Failures!, failure => failure.Contains("Specialist.MaxOutputTokens"));
        Assert.Contains(result.Failures!, failure => failure.Contains("Specialist.MaxRetries"));
    }

    [Fact]
    public void Validate_RejectsUnknownProviderAndMissingDeployment()
    {
        ModelOptions options = ValidOptions();
        options.Specialist.Provider = "Other";
        options.Specialist.DeploymentName = string.Empty;

        ValidateOptionsResult result = validator.Validate(null, options);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Failures!, failure => failure.Contains("Specialist.Provider"));
        Assert.Contains(result.Failures!, failure => failure.Contains("Specialist.DeploymentName"));
    }

    [Fact]
    public void Validate_RejectsNumericProviderValue()
    {
        ModelOptions options = ValidOptions();
        options.Specialist.Provider = "99";

        ValidateOptionsResult result = validator.Validate(null, options);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Failures!, failure => failure.Contains("Specialist.Provider"));
    }

    private static ModelOptions ValidOptions()
    {
        return new ModelOptions
        {
            Router = ValidModelSettings("router"),
            Specialist = ValidModelSettings("specialist")
        };
    }

    private static ModelSettings ValidModelSettings(string name)
    {
        return new ModelSettings
        {
            Endpoint = $"https://{name}.openai.azure.com/",
            DeploymentName = name,
            Provider = "AzureOpenAI"
        };
    }
}
