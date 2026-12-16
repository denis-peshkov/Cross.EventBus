namespace Cross.EventBus.Contract.Integrations;

/// <summary>
/// Base type for integration events published across services.
/// </summary>
/// <remarks>
/// An event is something that happened in the past, so its type name should use past tense.
/// An integration event may trigger side effects in other microservices, bounded contexts, or external systems.
/// </remarks>
public record IntegrationEvent
{
    public IntegrationEvent() : this(Guid.NewGuid(), DateTime.UtcNow)
    {
    }

    public IntegrationEvent(Guid id, DateTime createdAt)
    {
        Id = id;
        CreatedAt = createdAt;
    }

    [JsonInclude]
    public Guid Id { get; private set; }

    [JsonInclude]
    public DateTime CreatedAt { get; private set; }

    [JsonInclude]
    public Dictionary<string, string> Metadata { get; private set; } = new();
}
