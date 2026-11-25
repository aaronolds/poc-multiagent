using Azure;
using System.ClientModel;

namespace Orchestrator.Poc.Models;

public static class ModelRequestErrors
{
    public static bool IsProviderFailure(Exception exception)
    {
        return exception is HttpRequestException or ClientResultException or RequestFailedException or TimeoutException;
    }
}
