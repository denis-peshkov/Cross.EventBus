namespace Cross.EventBus.Services;

public class HeadersContextEventEnricher : IIntegrationEventEnricher
{
    private readonly IHeadersContextAccessor _headersContextAccessor;

    public HeadersContextEventEnricher(IHeadersContextAccessor headersContextAccessor)
    {
        _headersContextAccessor = headersContextAccessor;
    }

    public void Enrich(IntegrationEvent integrationEvent)
    {
        integrationEvent
            .WithHeadersContextMetadata(_headersContextAccessor)
            .WithRowVersionMetadata();
    }
}
