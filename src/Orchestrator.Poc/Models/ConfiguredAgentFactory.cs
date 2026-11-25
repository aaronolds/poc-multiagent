using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel.Primitives;
using Orchestrator.Poc.Configuration;

namespace Orchestrator.Poc.Models;

public sealed class ConfiguredAgentFactory : IModelAgentFactory
{
    private const string AzureModelScope = "https://ai.azure.com/.default";

    public AIAgent Create(ModelSettings settings)
    {
        var provider = Enum.Parse<ModelProvider>(settings.Provider, ignoreCase: true);
        var credential = new DefaultAzureCredential();

        return provider switch
        {
            ModelProvider.AzureOpenAI => CreateAzureOpenAIClient(settings, credential),
            ModelProvider.Foundry => CreateFoundryClient(settings, credential),
            _ => throw new InvalidOperationException($"Unsupported model provider: {settings.Provider}.")
        };
    }

    private static AIAgent CreateAzureOpenAIClient(
        ModelSettings settings,
        DefaultAzureCredential credential)
    {
        // The Azure OpenAI v1 bearer-token constructor is currently marked as an evaluation API.
#pragma warning disable OPENAI001
        var client = new OpenAIClient(
            new BearerTokenPolicy(credential, AzureModelScope),
            new OpenAIClientOptions { Endpoint = GetAzureOpenAIEndpoint(settings.Endpoint) });

#pragma warning restore OPENAI001
        return new ChatClientAgent(
            client.GetChatClient(settings.DeploymentName).AsIChatClient(),
            instructions: "You are a helpful assistant.",
            name: "DirectModel");
    }

    private static AIAgent CreateFoundryClient(
        ModelSettings settings,
        DefaultAzureCredential credential)
    {
        var projectClient = new AIProjectClient(new Uri(settings.Endpoint), credential);

        return projectClient.AsAIAgent(
            model: settings.DeploymentName,
            instructions: "You are a helpful assistant.",
            name: "DirectModel");
    }

    private static Uri GetAzureOpenAIEndpoint(string endpoint)
    {
        var uri = new Uri(endpoint);
        if (uri.AbsolutePath.TrimEnd('/').EndsWith("/openai/v1", StringComparison.OrdinalIgnoreCase))
        {
            return new Uri(uri.AbsoluteUri.TrimEnd('/') + "/");
        }

        return new Uri(uri, "openai/v1/");
    }
}
