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
    /// Optional RabbitMQ queue / Azure Service Bus subscription name; omit to keep the provider default.
    /// </param>
    IEventBusBuilder AddHandler<TEvent, THandler>(string? endpointName = null)
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>;
}
