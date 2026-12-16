namespace Cross.EventBus.Providers.AzureServiceBus.Extensions;

public static class EventBusBuilderExtensions
{
    /// <summary>
    /// Registers Azure Service Bus transport (<see cref="IEventBusTransport"/>) with default health check (<c>eventbus</c>).
    /// </summary>
    public static IEventBusBuilder UseAzureServiceBus(this IEventBusBuilder builder)
        => builder.UseAzureServiceBus(_ => { });

    /// <summary>
    /// Registers Azure Service Bus transport (<see cref="IEventBusTransport"/>).
    /// </summary>
    /// <example>
    /// <code>
    /// bus.UseAzureServiceBus(o =>
    /// {
    ///     o.Enabled = false;
    ///     o.Name = "ordering";
    ///     o.HealthChecks = hcBuilder;
    /// });
    /// </code>
    /// </example>
    public static IEventBusBuilder UseAzureServiceBus(
        this IEventBusBuilder builder,
        Action<AzureServiceBusEventBusBuilderOptions> configure)
    {
        if (builder == null)
        {
            throw new ArgumentNullException(nameof(builder));
        }

        if (configure == null)
        {
            throw new ArgumentNullException(nameof(configure));
        }

        var options = new AzureServiceBusEventBusBuilderOptions();
        configure(options);

        IHealthChecksBuilder? healthChecks = null;
        if (options.Enabled)
        {
            healthChecks = options.HealthChecks ?? builder.Services.AddHealthChecks();
        }

        builder.Services.AddAzureServiceBusModuleCore(builder.Configuration, healthChecks, options.Name);
        return builder;
    }
}
