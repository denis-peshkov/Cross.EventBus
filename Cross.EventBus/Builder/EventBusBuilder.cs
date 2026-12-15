namespace Cross.EventBus.Builder;

internal sealed class EventBusBuilder : IEventBusBuilder
{
    private readonly List<EventBusHandlerRegistration> _registrations = new List<EventBusHandlerRegistration>();

    public EventBusBuilder(IServiceCollection services, IConfiguration configuration)
    {
        Services = services ?? throw new ArgumentNullException(nameof(services));
        Configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public IServiceCollection Services { get; }

    public IConfiguration Configuration { get; }

    public IReadOnlyList<EventBusHandlerRegistration> Registrations => _registrations;

    public IEventBusBuilder AddHandler<TEvent, THandler>(string? endpointName = null)
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        Services.TryAddTransient<THandler>();
        _registrations.Add(
            new EventBusHandlerRegistration(
                typeof(TEvent),
                typeof(THandler),
                bus => bus.SubscribeAsync<TEvent, THandler>(endpointName)));

        return this;
    }

    public IEventBusBuilder SetEndpointNameFormatter(IEndpointNameFormatter formatter)
    {
        if (formatter == null)
        {
            throw new ArgumentNullException(nameof(formatter));
        }

        for (var i = Services.Count - 1; i >= 0; i--)
        {
            if (Services[i].ServiceType == typeof(IEndpointNameFormatter))
            {
                Services.RemoveAt(i);
            }
        }

        Services.AddSingleton(formatter);
        return this;
    }
}
