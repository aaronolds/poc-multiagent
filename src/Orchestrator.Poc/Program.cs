using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Orchestrator.Poc.Agents;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Interaction;
using Orchestrator.Poc.Models;
using Orchestrator.Poc.Orchestration;

bool direct = args.Contains("--direct", StringComparer.Ordinal);
HostApplicationBuilder builder = Host.CreateApplicationBuilder(args.Where(arg => arg != "--direct").ToArray());
builder.Services
    .AddOptions<ModelOptions>()
    .BindConfiguration(ModelOptions.SectionName)
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<ModelOptions>, ModelOptionsValidator>();
builder.Services.AddSingleton<IModelAgentFactory, ConfiguredAgentFactory>();
builder.Services.AddSingleton<AgentModelRequest>();
builder.Services.AddSingleton<DirectModelRequest>();
builder.Services.AddSingleton<SpecialistRegistry>();
builder.Services.AddSingleton<IntentRouter>();
builder.Services.AddSingleton<SessionHistory>();
builder.Services.AddSingleton<IExecutionOrchestrator, ExecutionOrchestrator>();
builder.Services.AddSingleton<ConversationConsole>();

using IHost host = builder.Build();
using var cancellation = new CancellationTokenSource();
ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};
Console.CancelKeyPress += cancelHandler;

try
{
    ModelOptions options = host.Services.GetRequiredService<IOptions<ModelOptions>>().Value;
    if (!direct)
    {
        ConversationConsole conversation = host.Services.GetRequiredService<ConversationConsole>();
        return await conversation.RunAsync(Console.In, Console.Out, Console.Error, cancellation.Token);
    }

    Console.Write("Prompt: ");
    string? prompt = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(prompt))
    {
        Console.Error.WriteLine("A non-empty prompt is required.");
        return 2;
    }

    DirectModelRequest request = host.Services.GetRequiredService<DirectModelRequest>();
    var response = await request.RunAsync(prompt, options.Specialist, cancellation.Token);
    Console.WriteLine(response.Text);
    return 0;
}
catch (OptionsValidationException exception)
{
    Console.Error.WriteLine($"Configuration error: {exception.Message}");
    return 2;
}
catch (Exception exception) when (ModelRequestErrors.GetMessage(exception) is not null)
{
    Console.Error.WriteLine(ModelRequestErrors.GetMessage(exception));
    return 1;
}
finally
{
    Console.CancelKeyPress -= cancelHandler;
}
