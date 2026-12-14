namespace Cross.EventBus.Providers.RabbitMQ.Options;

/// <summary>
/// Optional settings for <c>UseRabbitMq</c>.
/// </summary>
public sealed class RabbitMqEventBusBuilderOptions
{
    /// <summary>
    /// When <c>false</c>, RabbitMQ transport is registered without a health check. Default: <c>true</c>.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Health check name prefix (actual registration is <c>{Name}-rabbitmqbus-check</c>). Default: <c>eventbus</c>.
    /// </summary>
    public string Name { get; set; } = "eventbus";

    /// <summary>
    /// Existing health checks builder. When null and <see cref="Enabled"/> is true, uses <c>services.AddHealthChecks()</c>.
    /// </summary>
    public IHealthChecksBuilder? HealthChecks { get; set; }
}
