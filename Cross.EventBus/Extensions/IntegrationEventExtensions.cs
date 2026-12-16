namespace Cross.EventBus.Extensions;

public static class IntegrationEventExtensions
{
    public static IntegrationEvent WithHeadersContextMetadata(this IntegrationEvent integrationEvent, IHeadersContextAccessor headers)
    {
        if (headers.CorrelationId == default)
            return integrationEvent;

        var metadata = integrationEvent.Metadata;
        if (metadata.ContainsKey(nameof(headers.CorrelationId)))
            return integrationEvent;

        metadata[nameof(headers.CorrelationId)] = headers.CorrelationId.ToString();
        metadata[nameof(headers.SystemId)] = headers.SystemId.ToString();
        metadata[nameof(headers.BusinessId)] = headers.BusinessId.ToString();
        metadata[nameof(headers.LanguageCode)] = headers.LanguageCode;
        metadata[nameof(headers.CurrencyCode)] = headers.CurrencyCode;
        metadata[nameof(headers.UserAgentKind)] = headers.UserAgentKind.ToString();
        metadata[nameof(headers.UserId)] = headers.UserId.ToString();
        metadata[nameof(headers.UserAccessToken)] = headers.UserAccessToken;
        // metadata[nameof(headers.UserPermissions)] = headers.UserPermissions;
        // metadata[nameof(headers.UserScopes)] = headers.UserScopes;
        // metadata[nameof(headers.IsUser)] = headers.IsUser;

        return integrationEvent;
    }

    public static IntegrationEvent WithRowVersionMetadata(this IntegrationEvent integrationEvent)
    {
        var metadata = integrationEvent.Metadata;

        metadata["RowVersion"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();

        return integrationEvent;
    }

    public static long GetRowVersionMetadata(this IntegrationEvent integrationEvent)
    {
        long GetLong(string key) => long.Parse(integrationEvent.Metadata.GetValueOrDefault(key, "0"));

        var rowVersion = GetLong("RowVersion");

        return rowVersion;
    }
}
