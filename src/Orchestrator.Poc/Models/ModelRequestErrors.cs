using Azure;
using Azure.Identity;
using System.ClientModel;

namespace Orchestrator.Poc.Models;

public static class ModelRequestErrors
{
    public static string? GetMessage(Exception exception)
    {
        return exception switch
        {
            OperationCanceledException => "The model request timed out or was canceled.",
            AuthenticationFailedException => "Azure authentication failed. Sign in with an Azure developer identity and verify access to the configured model.",
            HttpRequestException or ClientResultException or RequestFailedException or TimeoutException =>
                "The model request failed. Check the configured endpoint, deployment, identity permissions, and network connection.",
            _ => null
        };
    }
}
