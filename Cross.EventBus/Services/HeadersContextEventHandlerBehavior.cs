namespace Cross.EventBus.Services;

/// <summary>
/// Restores <see cref="IHeadersContextAccessor"/> from event metadata before a single-message handler runs
/// (inverse of <see cref="HeadersContextEventEnricher"/> on publish).
/// </summary>
public class HeadersContextEventHandlerBehavior : IIntegrationEventHandlerBehavior
{
    private readonly IHeadersContextAccessor _headersContextAccessor;

    public HeadersContextEventHandlerBehavior(IHeadersContextAccessor headersContextAccessor)
    {
        _headersContextAccessor = headersContextAccessor;
    }

    public void Handle(IntegrationEvent integrationEvent)
    {
        var metadata = integrationEvent.Metadata;

        if (!metadata.Any())
        {
            return;
        }

        if (!metadata.TryGetValue(nameof(IHeadersContextAccessor.CorrelationId), out var correlationIdStr)
            || !Guid.TryParse(correlationIdStr, out var correlationId)
            || correlationId == Guid.Empty)
            return;

        int GetInt(string key) => int.Parse(metadata.GetValueOrDefault(key, "0"));
        string? GetString(string key) => metadata.GetValueOrDefault(key);
        Guid GetGuid(string key) => Guid.Parse(metadata.GetValueOrDefault(key));

        _headersContextAccessor.CorrelationId = correlationId;
        _headersContextAccessor.SystemId = GetInt(nameof(IHeadersContextAccessor.SystemId));
        _headersContextAccessor.BusinessId = GetInt(nameof(IHeadersContextAccessor.BusinessId));
        _headersContextAccessor.LanguageCode = GetString(nameof(IHeadersContextAccessor.LanguageCode));
        _headersContextAccessor.CurrencyCode = GetString(nameof(IHeadersContextAccessor.CurrencyCode));
        _headersContextAccessor.UserId = GetGuid(nameof(IHeadersContextAccessor.UserId));
        _headersContextAccessor.UserAccessToken = GetString(nameof(IHeadersContextAccessor.UserAccessToken));
        // _headersContextAccessor.UserPermissions = GetString(nameof(IHeadersContextAccessor.UserPermissions));
        // _headersContextAccessor.UserScopes = GetString(nameof(IHeadersContextAccessor.UserScopes));
        // _headersContextAccessor.IsUser = GetString(nameof(IHeadersContextAccessor.IsUser));

        var userAgentKindStr = GetString(nameof(IHeadersContextAccessor.UserAgentKind));
        _headersContextAccessor.UserAgentKind = Enum.TryParse<UserAgentKindEnum>(userAgentKindStr, out var userAgentKind)
            ? userAgentKind
            : default;
    }
}
