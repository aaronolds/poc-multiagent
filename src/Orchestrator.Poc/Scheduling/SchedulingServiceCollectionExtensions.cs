using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Orchestrator.Poc.Configuration;

namespace Orchestrator.Poc.Scheduling;

public static class SchedulingServiceCollectionExtensions
{
    public static IServiceCollection AddScheduledPrompts(this IServiceCollection services)
    {
        services.AddOptions<SchedulingOptions>()
            .Configure<IConfiguration>((options, configuration) =>
            {
                try
                {
                    configuration.GetSection(SchedulingOptions.SectionName)
                        .Bind(options, binder => binder.ErrorOnUnknownConfiguration = true);
                }
                catch (InvalidOperationException)
                {
                    throw new OptionsValidationException(SchedulingOptions.SectionName, typeof(SchedulingOptions),
                        ["Scheduling configuration could not be read. Check supported fields and boolean or numeric job value types."]);
                }
            })
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<SchedulingOptions>, SchedulingOptionsValidator>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IScheduledResultStore>(provider => new ScheduledResultStore(
            Path.Combine(provider.GetRequiredService<IHostEnvironment>().ContentRootPath, "output", "scheduled")));
        services.AddHostedService<ScheduledPromptWorker>();
        return services;
    }
}
