using Microsoft.Agents.AI;
using Orchestrator.Poc.Configuration;

namespace Orchestrator.Poc.Models;

public interface IModelAgentFactory
{
    AIAgent Create(ModelSettings settings, string instructions, string name);
}
