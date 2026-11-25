using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Orchestrator.Poc.Agents;
using Orchestrator.Poc.Configuration;
using Orchestrator.Poc.Models;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Services
    .AddOptions<ModelOptions>()
    .BindConfiguration(ModelOptions.SectionName)
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<ModelOptions>, ModelOptionsValidator>();
builder.Services.AddSingleton<IModelAgentFactory, ConfiguredAgentFactory>();
builder.Services.AddSingleton<DirectModelRequest>();
builder.Services.AddSingleton<SpecialistRegistry>();

using IHost host = builder.Build();

try
{
    ModelOptions options = host.Services.GetRequiredService<IOptions<ModelOptions>>().Value;
    Console.Write("Prompt: ");
    string? prompt = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(prompt))
    {
        Console.Error.WriteLine("A non-empty prompt is required.");
        return 2;
    }

    DirectModelRequest request = host.Services.GetRequiredService<DirectModelRequest>();
    var response = await request.RunAsync(prompt, options.Specialist, CancellationToken.None);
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
