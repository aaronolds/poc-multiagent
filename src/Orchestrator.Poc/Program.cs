using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Orchestrator.Poc.Agents;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Diagnostics;
using Orchestrator.Poc.Evaluation;
using Orchestrator.Poc.Interaction;
using Orchestrator.Poc.Models;
using Orchestrator.Poc.Orchestration;
using Orchestrator.Poc.Scheduling;

bool direct = args.Contains("--direct", StringComparer.Ordinal);
bool scheduledOnly = args.Contains("--scheduled-only", StringComparer.Ordinal);
bool evaluateRouting = args.Contains("--evaluate-routing", StringComparer.Ordinal);
if (new[] { direct, scheduledOnly, evaluateRouting }.Count(enabled => enabled) > 1)
{
    Console.Error.WriteLine("Choose only one of --direct, --scheduled-only, or --evaluate-routing.");
    return 2;
}

HostApplicationBuilder builder = Host.CreateApplicationBuilder(
    args.Where(arg => arg is not "--direct" and not "--scheduled-only" and not "--evaluate-routing").ToArray());
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.UseUtcTimestamp = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
});
builder.Services.AddSingleton<ExecutionDiagnostics>();
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(ExecutionDiagnostics.SourceName))
    .WithTracing(tracing =>
    {
        tracing.AddSource(ExecutionDiagnostics.SourceName);
        if (builder.Configuration.GetValue<bool>("Diagnostics:ConsoleTracing"))
        {
            tracing.AddConsoleExporter();
        }
    });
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
builder.Services.AddSingleton<RoutingEvaluation>();
if (!direct && !evaluateRouting)
{
    builder.Services.AddScheduledPrompts();
}

using IHost host = builder.Build();
using var cancellation = new CancellationTokenSource();
using CancellationTokenRegistration stoppingRegistration = host.Services.GetRequiredService<IHostApplicationLifetime>()
    .ApplicationStopping.Register(cancellation.Cancel);
bool hostStarted = false;
ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};
Console.CancelKeyPress += cancelHandler;

try
{
    ModelOptions options = host.Services.GetRequiredService<IOptions<ModelOptions>>().Value;
    if (evaluateRouting)
    {
        RoutingDataset dataset = await RoutingDataset.LoadAsync(
            Path.Combine(AppContext.BaseDirectory, "evaluations", "routing-cases.v1.jsonl"), cancellation.Token);
        await host.StartAsync(cancellation.Token);
        hostStarted = true;
        RoutingEvaluationReport report = await host.Services.GetRequiredService<RoutingEvaluation>()
            .RunAsync(dataset, cancellation.Token);
        string path = await RoutingEvaluation.SaveAsync(report,
            Path.Combine(builder.Environment.ContentRootPath, "output", "evaluations"));
        await RoutingEvaluation.WriteSummaryAsync(report, Console.Out);
        Console.WriteLine($"Evaluation report: {path}");
        return report.MeetsPocTarget ? 0 : 1;
    }

    if (!direct)
    {
        if (scheduledOnly && !host.Services.GetRequiredService<IOptions<SchedulingOptions>>().Value.Jobs.Any(job => job.Enabled))
        {
            Console.Error.WriteLine("Scheduler-only mode requires at least one enabled job.");
            return 2;
        }

        await host.StartAsync(cancellation.Token);
        hostStarted = true;
        if (scheduledOnly)
        {
            await host.WaitForShutdownAsync(cancellation.Token);
            return 0;
        }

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
catch (Exception exception) when (evaluateRouting && exception is IOException or InvalidDataException or UnauthorizedAccessException)
{
    Console.Error.WriteLine("The routing dataset could not be read or the evaluation report could not be saved.");
    return 2;
}
catch (Exception exception) when (ModelRequestErrors.GetMessage(exception) is not null)
{
    Console.Error.WriteLine(ModelRequestErrors.GetMessage(exception));
    return 1;
}
finally
{
    if (hostStarted)
    {
        await host.StopAsync();
    }

    Console.CancelKeyPress -= cancelHandler;
}
