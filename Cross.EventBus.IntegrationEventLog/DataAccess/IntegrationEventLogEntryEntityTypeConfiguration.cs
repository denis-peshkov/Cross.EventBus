namespace Cross.EventBus.IntegrationEventLog.DataAccess;

public class IntegrationEventLogEntryEntityTypeConfiguration : IEntityTypeConfiguration<IntegrationEventLogEntryEntity>
{
    public void Configure(EntityTypeBuilder<IntegrationEventLogEntryEntity> builder)
    {
        builder.HasKey(x => x.Id).HasName($"PK_{nameof(IntegrationEventLogContext.IntegrationEventLog)}");
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.EventTypeName).IsRequired();
        builder.Property(x => x.Content).IsRequired();
        builder.Property(x => x.State).IsRequired();
        builder.Property(x => x.TimesSent).IsRequired();
        builder.Ignore(x => x.EventTypeShortName);
        builder.Ignore(x => x.IntegrationEvent);
    }
}
