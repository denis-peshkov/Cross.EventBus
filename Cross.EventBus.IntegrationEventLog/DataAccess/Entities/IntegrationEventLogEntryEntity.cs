namespace Cross.EventBus.IntegrationEventLog.DataAccess.Entities;

public class IntegrationEventLogEntryEntity
{
    private IntegrationEventLogEntryEntity()
    {
    }

    public IntegrationEventLogEntryEntity(IntegrationEvent ev, Guid transactionId)
    {
        Id = ev.Id;
        CreatedAt = ev.CreatedAt;
        EventTypeName = ev.GetType().FullName;
        Content = JsonSerializer.Serialize(
            ev,
            ev.GetType(),
            new JsonSerializerOptions
            {
                WriteIndented = true
            });
        TransactionId = transactionId.ToString();
        State = EventStateEnum.NotPublished;
        TimesSent = 0;
    }

    public Guid Id { get; set; }

    public DateTime CreatedAt { get; private set; }

    public string EventTypeName { get; private set; }

    public string Content { get; private set; }

    public EventStateEnum State { get; set; }

    public int TimesSent { get; set; }

    public string TransactionId { get; private set; }

    public string EventTypeShortName => EventTypeName?.Split('.').Last();

    public IntegrationEvent IntegrationEvent { get; private set; }

    public IntegrationEventLogEntryEntity DeserializeJsonContent(Type type)
    {
        IntegrationEvent = JsonSerializer.Deserialize(
            Content,
            type,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) as IntegrationEvent;
        return this;
    }
}
