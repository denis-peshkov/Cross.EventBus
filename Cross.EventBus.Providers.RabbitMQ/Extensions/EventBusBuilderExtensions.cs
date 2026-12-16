namespace Cross.EventBus.Providers.RabbitMQ.Extensions;

public static class EventBusBuilderExtensions
{
    /// <summary>
    /// Registers RabbitMQ transport (<see cref="IEventBusTransport"/>) with default health check (<c>eventbus</c>).
    /// </summary>
    public static IEventBusBuilder UseRabbitMq(this IEventBusBuilder builder)
        => builder.UseRabbitMq(_ => { });

    /// <summary>
    /// Registers RabbitMQ transport (<see cref="IEventBusTransport"/>).
    /// </summary>
    /// <example>
    /// <code>
    /// bus.UseRabbitMq(o =>
    /// {
    ///     o.Enabled = false;           // no health check
    ///     o.Name = "ordering";         // ordering-rabbitmqbus-check
    ///     o.HealthChecks = hcBuilder;  // reuse existing builder
    /// });
    /// </code>
    /// </example>
    public static IEventBusBuilder UseRabbitMq(
        this IEventBusBuilder builder,
        Action<RabbitMqEventBusBuilderOptions> configure)
    {
        if (builder == null)
        {
            throw new ArgumentNullException(nameof(builder));
        }

        if (configure == null)
        {
            throw new ArgumentNullException(nameof(configure));
        }

        var options = new RabbitMqEventBusBuilderOptions();
        configure(options);

        IHealthChecksBuilder? healthChecks = null;
        if (options.Enabled)
        {
            healthChecks = options.HealthChecks ?? builder.Services.AddHealthChecks();
        }

        builder.Services.AddRabbitMqModuleCore(builder.Configuration, healthChecks, options.Name);
        return builder;
    }
}
