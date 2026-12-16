namespace Cross.EventBus.Contract.Tests.Events;

/// <summary>
/// Integration event whose payload cannot be JSON-serialized — used to assert logging helpers do not throw.
/// </summary>
public record UnserializableIntegrationEvent : IntegrationEvent
{
    // Touches instance state so analyzers do not suggest making this static.
    public string Boom => throw new InvalidOperationException($"serialize boom {Id}");
}
