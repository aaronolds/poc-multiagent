using System.ClientModel;
using Azure;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Orchestrator.Poc.Configuration;

namespace Orchestrator.Poc.Models;

public sealed class AgentModelRequest
{
    public async Task<AgentResponse> RunAsync(
        AIAgent agent,
        IReadOnlyList<ChatMessage> messages,
        ModelSettings settings,
        CancellationToken cancellationToken,
        ChatResponseFormat? responseFormat = null,
        bool retryTransientFailures = true)
    {
        ValidateSettings(settings);
        var runOptions = new ChatClientAgentRunOptions(
            new ChatOptions { MaxOutputTokens = settings.MaxOutputTokens, ResponseFormat = responseFormat });
        int maxRetries = retryTransientFailures ? settings.MaxRetries : 0;

        for (int attempt = 0; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));

            try
            {
                AgentResponse response = await agent.RunAsync(
                    messages.Select(message => message.Clone()).ToArray(),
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
                attempt < maxRetries)
            {
                await DelayBeforeRetryAsync(attempt, cancellationToken);
            }
            catch (ClientResultException exception) when (IsTransientStatus(exception.Status) && attempt < maxRetries)
            {
                await DelayBeforeRetryAsync(attempt, cancellationToken);
            }
            catch (RequestFailedException exception) when (IsTransientStatus(exception.Status) && attempt < maxRetries)
            {
                await DelayBeforeRetryAsync(attempt, cancellationToken);
            }
        }
    }

    internal static void ValidateSettings(ModelSettings settings)
    {
        string[] failures = settings.Validate(nameof(ModelSettings)).ToArray();
        if (failures.Length > 0)
        {
            throw new OptionsValidationException(nameof(ModelSettings), typeof(ModelSettings), failures);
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
