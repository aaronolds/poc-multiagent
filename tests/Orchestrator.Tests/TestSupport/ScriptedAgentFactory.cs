using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Models;

namespace Orchestrator.Tests.TestSupport;

public sealed class ScriptedAgentFactory : IModelAgentFactory
{
    private readonly Func<string, string, AIAgent> createAgent;

    public ScriptedAgentFactory(AIAgent agent)
    {
        createAgent = (_, _) => agent;
    }

    public ScriptedAgentFactory(Func<string, IChatClient> chatClientFactory)
    {
        createAgent = (instructions, name) => new ChatClientAgent(
            chatClientFactory(name), instructions: instructions, name: name);
    }

    public List<ModelSettings> Configurations { get; } = [];

    public AIAgent Create(ModelSettings settings, string instructions, string name)
    {
        Configurations.Add(settings);
        return createAgent(instructions, name);
    }
}
