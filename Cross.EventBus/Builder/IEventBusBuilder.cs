namespace Cross.EventBus.Builder;

/// <summary>
/// Fluent registration for EventBus handlers and transport modules.
/// </summary>
public interface IEventBusBuilder
{
    IServiceCollection Services { get; }

    IConfiguration Configuration { get; }

    /// <summary>
    /// Registers <typeparamref name="THandler"/> in DI and schedules <c>SubscribeAsync</c> on host start.
    /// </summary>
    /// <param name="endpointName">
    /// Optional RabbitMQ queue / Azure Service Bus subscription name; omit to keep the provider default / formatter.
    /// Explicit names take priority over <see cref="SetEndpointNameFormatter"/>.
    /// </param>
    IEventBusBuilder AddHandler<TEvent, THandler>(string? endpointName = null)
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>;

    /// <summary>
    /// Sets the endpoint name formatter used when <see cref="AddHandler{TEvent,THandler}"/> has no explicit name.
    /// Default is <c>{EventName}.{SubscriptionClientName}</c>.
    /// </summary>
    IEventBusBuilder SetEndpointNameFormatter(IEndpointNameFormatter formatter);
}
