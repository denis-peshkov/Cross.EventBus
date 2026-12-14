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
    IEventBusBuilder AddHandler<TEvent, THandler>()
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>;
}
