using Azure;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Orchestrator.Poc.Configuration;
using System.ClientModel;

namespace Orchestrator.Poc.Models;

public sealed class DirectModelRequest(IModelAgentFactory agentFactory)
{
    public async Task<AgentResponse> RunAsync(
        string prompt,
        ModelSettings settings,
        CancellationToken cancellationToken)
    {
        string[] failures = settings.Validate(nameof(ModelSettings)).ToArray();
        if (failures.Length > 0)
        {
            throw new OptionsValidationException(nameof(ModelSettings), typeof(ModelSettings), failures);
        }

        cancellationToken.ThrowIfCancellationRequested();
        AIAgent agent = agentFactory.Create(settings, "You are a helpful assistant.", "DirectModel");
        var runOptions = new ChatClientAgentRunOptions(
            new ChatOptions { MaxOutputTokens = settings.MaxOutputTokens });

        for (int attempt = 0; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));

            try
            {
                AgentResponse response = await agent.RunAsync(
                    prompt,
                    options: runOptions,
                    cancellationToken: timeout.Token).WaitAsync(timeout.Token);
                timeout.Token.ThrowIfCancellationRequested();
                return response;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"The model request exceeded {settings.TimeoutSeconds} seconds.");
            }
            catch (HttpRequestException exception) when (
                (!exception.StatusCode.HasValue || IsTransientStatus((int)exception.StatusCode.Value)) &&
                attempt < settings.MaxRetries)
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
        return status is 408 or 429 or >= 500 and <= 599;
    }

    private static Task DelayBeforeRetryAsync(int attempt, CancellationToken cancellationToken)
    {
        int delayMilliseconds = Math.Min(250 * (1 << attempt), 4000);
        return Task.Delay(TimeSpan.FromMilliseconds(delayMilliseconds), cancellationToken);
    }
}
