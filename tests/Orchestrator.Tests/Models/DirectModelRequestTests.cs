using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;
using Azure;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Models;
using Orchestrator.Tests.TestSupport;

namespace Orchestrator.Tests.Models;

public sealed class DirectModelRequestTests
{
    private const string SensitiveDetails = "private-prompt https://private-endpoint/ credential-value";

    [Theory]
    [InlineData("AzureOpenAI")]
    [InlineData("Foundry")]
    public async Task RunAsync_ForwardsPromptAndLimitsAndReturnsScriptedResponse(string provider)
    {
        using var client = new ScriptedChatClient();
        const string instructions = "Answer the supplied request without changing its context.";
        var factory = new ScriptedAgentFactory(new ChatClientAgent(client, instructions: instructions));
        var request = new DirectModelRequest(factory, new AgentModelRequest());
        ModelSettings settings = ValidSettings(provider);
        settings.MaxOutputTokens = 37;
        const string prompt = "Explain this design.\nPreserve the second line.";
        client.EnqueueResponse("A scripted answer.");

        AgentResponse response = await request.RunAsync(prompt, settings, CancellationToken.None);

        Assert.Equal("A scripted answer.", response.Text);
        Assert.Same(settings, Assert.Single(factory.Configurations));
        ChatRequest captured = Assert.Single(client.Requests);
        Assert.Equal(instructions, captured.Options?.Instructions);
        Assert.Equal(prompt, Assert.Single(captured.Messages, message => message.Role == ChatRole.User).Text);
        Assert.Equal(37, captured.Options?.MaxOutputTokens);
        Assert.True(captured.CancellationToken.CanBeCanceled);
    }

    [Fact]
    public async Task RunAsync_RejectsInvalidSettingsBeforeCreatingAgent()
    {
        using var client = new ScriptedChatClient();
        var factory = new ScriptedAgentFactory(new ChatClientAgent(client));
        var request = new DirectModelRequest(factory, new AgentModelRequest());
        ModelSettings settings = ValidSettings();
        settings.Provider = SensitiveDetails;
        settings.Endpoint = SensitiveDetails;
        settings.DeploymentName = string.Empty;
        settings.TimeoutSeconds = 0;
        settings.MaxOutputTokens = 0;
        settings.MaxRetries = 6;

        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(
            () => request.RunAsync("Prompt", settings, CancellationToken.None));

        Assert.Equal(6, exception.Failures.Count());
        Assert.DoesNotContain(SensitiveDetails, exception.Message);
        Assert.Empty(factory.Configurations);
        Assert.Empty(client.Requests);
    }

    [Theory]
    [InlineData("Transport")]
    [InlineData("OpenAI")]
    [InlineData("Azure")]
    public async Task RunAsync_RetriesTransientFailureThenReturnsSuccess(string failureKind)
    {
        using var client = new ScriptedChatClient();
        var factory = new ScriptedAgentFactory(new ChatClientAgent(client));
        var request = new DirectModelRequest(factory, new AgentModelRequest());
        ModelSettings settings = ValidSettings();
        settings.MaxRetries = 1;
        client.EnqueueFailure(ProviderFailure(failureKind, 429));
        client.EnqueueResponse("Recovered.");

        AgentResponse response = await request.RunAsync("Original prompt", settings, CancellationToken.None);

        Assert.Equal("Recovered.", response.Text);
        Assert.Single(factory.Configurations);
        Assert.Equal(2, client.Requests.Count);
        Assert.All(client.Requests, captured =>
        {
            Assert.Equal("Original prompt", Assert.Single(captured.Messages, message => message.Role == ChatRole.User).Text);
            Assert.Equal(settings.MaxOutputTokens, captured.Options?.MaxOutputTokens);
        });
    }

    [Theory]
    [InlineData("Transport", 0)]
    [InlineData("OpenAI", 1)]
    [InlineData("Azure", 2)]
    public async Task RunAsync_StopsAtRetryLimitAndSanitizesFailure(string failureKind, int maxRetries)
    {
        using var client = new ScriptedChatClient();
        var request = CreateRequest(client);
        ModelSettings settings = ValidSettings();
        settings.MaxRetries = maxRetries;
        Exception failure = ProviderFailure(failureKind, 503);
        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            client.EnqueueFailure(failure);
        }
        client.EnqueueResponse("Must not be requested.");

        Exception exception = await Assert.ThrowsAnyAsync<Exception>(
            () => request.RunAsync("Prompt", settings, CancellationToken.None));

        Assert.Same(failure, exception);
        Assert.Equal(maxRetries + 1, client.Requests.Count);
        AssertSanitized(exception);
    }

    [Theory]
    [InlineData("OpenAI", 400)]
    [InlineData("Azure", 403)]
    [InlineData("Http", 401)]
    public async Task RunAsync_DoesNotRetryNonTransientFailure(string failureKind, int status)
    {
        using var client = new ScriptedChatClient();
        var request = CreateRequest(client);
        ModelSettings settings = ValidSettings();
        settings.MaxRetries = 2;
        Exception failure = ProviderFailure(failureKind, status);
        client.EnqueueFailure(failure);
        client.EnqueueResponse("Must not be requested.");

        Exception exception = await Assert.ThrowsAnyAsync<Exception>(
            () => request.RunAsync("Prompt", settings, CancellationToken.None));

        Assert.Same(failure, exception);
        Assert.Single(client.Requests);
        AssertSanitized(exception);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RunAsync_BoundsTimeoutEvenIfClientIgnoresCancellation(bool observesCancellation)
    {
        using var client = new ScriptedChatClient();
        var pending = new TaskCompletionSource<ChatResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Enqueue(token => observesCancellation ? pending.Task.WaitAsync(token) : pending.Task);
        var request = CreateRequest(client);
        ModelSettings settings = ValidSettings();
        settings.TimeoutSeconds = 1;
        settings.MaxRetries = 2;

        try
        {
            TimeoutException exception = await Assert.ThrowsAsync<TimeoutException>(
                () => request.RunAsync("Prompt", settings, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10)));

            Assert.Equal("The model request exceeded 1 seconds.", exception.Message);
            Assert.True(Assert.Single(client.Requests).CancellationToken.IsCancellationRequested);
            AssertSanitized(exception);
        }
        finally
        {
            pending.TrySetResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Late response.")));
        }
    }

    [Fact]
    public async Task RunAsync_DoesNotCreateAgentWhenAlreadyCanceled()
    {
        using var client = new ScriptedChatClient();
        var factory = new ScriptedAgentFactory(new ChatClientAgent(client));
        var request = new DirectModelRequest(factory, new AgentModelRequest());
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => request.RunAsync("Prompt", ValidSettings(), cancellation.Token));

        Assert.Empty(factory.Configurations);
        Assert.Empty(client.Requests);
    }

    [Fact]
    public async Task RunAsync_PropagatesCallerCancellationWithoutRetryingOrTimingOut()
    {
        using var client = new ScriptedChatClient();
        using var cancellation = new CancellationTokenSource();
        client.Enqueue(token =>
        {
            cancellation.Cancel();
            return Task.FromCanceled<ChatResponse>(token);
        });
        var request = CreateRequest(client);
        ModelSettings settings = ValidSettings();
        settings.MaxRetries = 2;

        OperationCanceledException exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => request.RunAsync("Prompt", settings, cancellation.Token));

        Assert.Single(client.Requests);
        AssertSanitized(exception);
    }

    [Fact]
    public async Task RunAsync_CancellationStopsRetryBackoff()
    {
        using var client = new ScriptedChatClient();
        using var cancellation = new CancellationTokenSource();
        client.Enqueue(_ =>
        {
            cancellation.Cancel();
            return Task.FromException<ChatResponse>(new HttpRequestException(SensitiveDetails));
        });
        var request = CreateRequest(client);
        ModelSettings settings = ValidSettings();
        settings.MaxRetries = 2;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => request.RunAsync("Prompt", settings, cancellation.Token));

        Assert.Single(client.Requests);
    }

    [Fact]
    public async Task RunAsync_DoesNotRetryAuthenticationFailureAndSanitizesDetails()
    {
        using var client = new ScriptedChatClient();
        var request = CreateRequest(client);
        ModelSettings settings = ValidSettings();
        settings.MaxRetries = 2;
        client.EnqueueFailure(new AuthenticationFailedException(SensitiveDetails));

        AuthenticationFailedException exception = await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => request.RunAsync("Prompt", settings, CancellationToken.None));

        Assert.Single(client.Requests);
        AssertSanitized(exception);
    }

    [Fact]
    public async Task ScriptedClient_CapturesContextAndReturnsSequentialRoutingAndAnswerResponses()
    {
        using var client = new ScriptedChatClient();
        const string route = """{"agentId":"CSharp","reason":"Implementation request"}""";
        client.EnqueueResponse(route);
        client.EnqueueResponse("Use a cancellation token.");
        var agent = new ChatClientAgent(client, instructions: "Keep the supplied context.");
        ChatMessage[] context =
        [
            new(ChatRole.User, "We chose an asynchronous design."),
            new(ChatRole.Assistant, "Use async operations."),
            new(ChatRole.User, "How should cancellation work?")
        ];

        AgentResponse routingResponse = await agent.RunAsync(context);
        AgentResponse answerResponse = await agent.RunAsync(context);

        Assert.Equal(route, routingResponse.Text);
        Assert.Equal("Use a cancellation token.", answerResponse.Text);
        Assert.Equal(2, client.Requests.Count);
        Assert.All(client.Requests, captured =>
        {
            Assert.Equal("Keep the supplied context.", captured.Options?.Instructions);
            Assert.Equal(context.Select(message => message.Text),
                captured.Messages.Where(message => message.Role != ChatRole.System).Select(message => message.Text));
        });
    }

    private static DirectModelRequest CreateRequest(ScriptedChatClient client)
    {
        return new DirectModelRequest(new ScriptedAgentFactory(new ChatClientAgent(client)), new AgentModelRequest());
    }

    private static ModelSettings ValidSettings(string provider = "AzureOpenAI")
    {
        return new ModelSettings
        {
            Provider = provider,
            Endpoint = provider == "Foundry"
                ? "https://offline.services.ai.azure.com/api/projects/offline"
                : "https://offline.openai.azure.com/",
            DeploymentName = "offline-model"
        };
    }

    private static Exception ProviderFailure(string kind, int status)
    {
        return kind switch
        {
            "Transport" => new HttpRequestException(SensitiveDetails),
            "Http" => new HttpRequestException(SensitiveDetails, null, (HttpStatusCode)status),
            "OpenAI" => new ClientResultException(SensitiveDetails, new ScriptedPipelineResponse(status)),
            "Azure" => new RequestFailedException(status, SensitiveDetails),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    private static void AssertSanitized(Exception exception)
    {
        string message = Assert.IsType<string>(ModelRequestErrors.GetMessage(exception));
        Assert.DoesNotContain(SensitiveDetails, message);
        Assert.DoesNotContain("private-endpoint", message);
        Assert.DoesNotContain("credential-value", message);
        Assert.InRange(message.Length, 1, 200);
    }

    private sealed class ScriptedPipelineResponse(int status) : PipelineResponse
    {
        public override int Status => status;

        public override string ReasonPhrase => "Scripted failure";

        protected override PipelineResponseHeaders HeadersCore => null!;

        protected override bool IsErrorCore { get; set; } = true;

        public override Stream? ContentStream { get; set; }

        public override BinaryData Content => BinaryData.FromString("{}");

        public override BinaryData BufferContent(CancellationToken cancellationToken = default) => Content;

        public override ValueTask<BinaryData> BufferContentAsync(CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(Content);

        public override void Dispose()
        {
        }
    }
}
