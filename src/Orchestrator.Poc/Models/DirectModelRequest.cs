using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Orchestrator.Poc.Configuration;

namespace Orchestrator.Poc.Models;

public sealed class DirectModelRequest(IModelAgentFactory agentFactory, AgentModelRequest modelRequest)
{
    public async Task<AgentResponse> RunAsync(
        string prompt,
        ModelSettings settings,
        CancellationToken cancellationToken)
    {
        AgentModelRequest.ValidateSettings(settings);
        cancellationToken.ThrowIfCancellationRequested();
        AIAgent agent = agentFactory.Create(settings, "You are a helpful assistant.", "DirectModel");
        return await modelRequest.RunAsync(agent, [new ChatMessage(ChatRole.User, prompt)], settings, cancellationToken);
    }
}
