namespace Cross.EventBus.Contract.Integrations;

/// <remarks>
/// Примечания к событиям интеграции:
/// Событие - это «что-то, что произошло в прошлом», поэтому его название должно быть в прошедшем времени.
/// Событие интеграции - это событие, которое может вызывать побочные эффекты для других микросервисов, ограниченных контекстов или внешних систем.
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
