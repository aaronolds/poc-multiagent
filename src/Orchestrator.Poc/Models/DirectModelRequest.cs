using Azure;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Orchestrator.Poc.Configuration;
using System.ClientModel;

namespace Orchestrator.Poc.Models;

public sealed class DirectModelRequest(ConfiguredAgentFactory agentFactory)
{
    public async Task<AgentResponse> RunAsync(
        string prompt,
        ModelSettings settings,
        CancellationToken cancellationToken)
    {
        AIAgent agent = agentFactory.Create(settings);
        var runOptions = new ChatClientAgentRunOptions(
            new ChatOptions { MaxOutputTokens = settings.MaxOutputTokens });

        for (int attempt = 0; ; attempt++)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));

            try
            {
                return await agent.RunAsync(
                    prompt,
                    options: runOptions,
                    cancellationToken: timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"The model request exceeded {settings.TimeoutSeconds} seconds.");
            }
            catch (HttpRequestException) when (attempt < settings.MaxRetries)
            {
                await DelayBeforeRetryAsync(attempt, cancellationToken);
            }
            catch (ClientResultException exception) when (
                IsTransientStatus(exception.Status) && attempt < settings.MaxRetries)
            {
                await DelayBeforeRetryAsync(attempt, cancellationToken);
            }
            catch (RequestFailedException exception) when (
                IsTransientStatus(exception.Status) && attempt < settings.MaxRetries)
            {
                await DelayBeforeRetryAsync(attempt, cancellationToken);
            }
        }
    }

    private static bool IsTransientStatus(int status)
    {
        return status is 408 or 429 || status >= 500;
    }

    private static Task DelayBeforeRetryAsync(int attempt, CancellationToken cancellationToken)
    {
        int delayMilliseconds = Math.Min(250 * (1 << attempt), 4000);
        return Task.Delay(TimeSpan.FromMilliseconds(delayMilliseconds), cancellationToken);
    }
}
