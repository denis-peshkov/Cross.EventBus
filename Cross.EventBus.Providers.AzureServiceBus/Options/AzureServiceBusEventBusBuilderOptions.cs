namespace Cross.EventBus.Providers.AzureServiceBus.Options;

/// <summary>
/// Optional settings for <c>UseAzureServiceBus</c>.
/// </summary>
public sealed class AzureServiceBusEventBusBuilderOptions
{
    /// <summary>
    /// When <c>false</c>, Azure Service Bus transport is registered without a health check. Default: <c>true</c>.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Health check name prefix (actual registration is <c>{Name}-azureservicebus-check</c>). Default: <c>eventbus</c>.
    /// </summary>
    public string Name { get; set; } = "eventbus";

    /// <summary>
    /// Existing health checks builder. When null and <see cref="Enabled"/> is true, uses <c>services.AddHealthChecks()</c>.
    /// </summary>
    public IHealthChecksBuilder? HealthChecks { get; set; }
}
