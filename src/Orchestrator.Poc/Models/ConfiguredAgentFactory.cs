using Azure.AI.Extensions.OpenAI;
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

    public AIAgent Create(ModelSettings settings, string instructions, string name)
    {
        var provider = Enum.Parse<ModelProvider>(settings.Provider, ignoreCase: true);
        var credential = new DefaultAzureCredential();

        return provider switch
        {
            ModelProvider.AzureOpenAI => CreateAzureOpenAIClient(settings, credential, instructions, name),
            ModelProvider.Foundry => CreateFoundryClient(settings, credential, instructions, name),
            _ => throw new InvalidOperationException($"Unsupported model provider: {settings.Provider}.")
        };
    }

    private static AIAgent CreateAzureOpenAIClient(
        ModelSettings settings,
        DefaultAzureCredential credential,
        string instructions,
        string name)
    {
        // The Azure OpenAI v1 bearer-token constructor is currently marked as an evaluation API.
#pragma warning disable OPENAI001
        var client = new OpenAIClient(
            new BearerTokenPolicy(credential, AzureModelScope),
            new OpenAIClientOptions
            {
                Endpoint = GetAzureOpenAIEndpoint(settings.Endpoint),
                RetryPolicy = new ClientRetryPolicy(0)
            });

#pragma warning restore OPENAI001
        return new ChatClientAgent(
            client.GetChatClient(settings.DeploymentName).AsIChatClient(),
            instructions: instructions,
            name: name);
    }

    private static AIAgent CreateFoundryClient(
        ModelSettings settings,
        DefaultAzureCredential credential,
        string instructions,
        string name)
    {
        var projectClient = new AIProjectClient(new Uri(settings.Endpoint), credential,
            new AIProjectClientOptions { RetryPolicy = new ClientRetryPolicy(0) });
        var client = projectClient.GetProjectOpenAIClient(
            new ProjectOpenAIClientOptions { RetryPolicy = new ClientRetryPolicy(0) });

        // The Responses API adapter is currently marked as an evaluation API.
#pragma warning disable OPENAI001
        return new ChatClientAgent(
            client.GetProjectResponsesClientForModel(settings.DeploymentName).AsIChatClient(settings.DeploymentName),
            instructions: instructions,
            name: name);
#pragma warning restore OPENAI001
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
