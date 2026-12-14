namespace Cross.EventBus.IntegrationEventLog.Infrastructure;

public class IntegrationEventLogContext : DbContext
{
    public IntegrationEventLogContext(DbContextOptions<IntegrationEventLogContext> options)
        : base(options)
    {
    }

    public DbSet<IntegrationEventLogEntryEntity> IntegrationEventLog { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new IntegrationEventLogEntryEntityTypeConfiguration());
    }
}
