using Azure;
using Azure.Identity;
using Microsoft.Extensions.Options;
using System.ClientModel;

namespace Orchestrator.Poc.Models;

public static class ModelRequestErrors
{
    public static string GetCode(Exception exception)
    {
        return exception switch
        {
            OperationCanceledException => "Cancelled",
            TimeoutException => "ModelTimeout",
            AuthenticationFailedException => "AuthenticationFailure",
            OptionsValidationException => "ConfigurationError",
            HttpRequestException or ClientResultException or RequestFailedException => "ProviderFailure",
            _ => "ExecutionFailure"
        };
    }

    public static string? GetMessage(Exception exception)
    {
        return exception switch
        {
            OperationCanceledException => "The model request timed out or was canceled.",
            OptionsValidationException => "The model configuration is invalid.",
            AuthenticationFailedException => "Azure authentication failed. Sign in with an Azure developer identity and verify access to the configured model.",
            HttpRequestException or ClientResultException or RequestFailedException or TimeoutException =>
                "The model request failed. Check the configured endpoint, deployment, identity permissions, and network connection.",
            _ => null
        };
    }
}
