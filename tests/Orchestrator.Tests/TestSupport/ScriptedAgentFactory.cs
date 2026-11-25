using Microsoft.Agents.AI;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Models;

namespace Orchestrator.Tests.TestSupport;

public sealed class ScriptedAgentFactory(AIAgent agent) : IModelAgentFactory
{
    public List<ModelSettings> Configurations { get; } = [];

    public AIAgent Create(ModelSettings settings)
    {
        Configurations.Add(settings);
        return agent;
    }
}
