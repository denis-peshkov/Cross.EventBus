namespace Cross.EventBus.IntegrationEventLog.Extensions;

public static class MigrationsConfiguration
{
    // public static IHost CreateMigrationWithIntegrationEventLog<TContext, TContextSeed>(this IHost host, IConfiguration configuration, MigrationModeEnum migrationMode, SeedModeEnum seedMode, string appName, ILogger logger)
    //     where TContext : DbContext
    // {
    //     host.CreateIntegrationEventLogMigration();
    //
    //     return host;
    // }
    //
    // private static void CreateIntegrationEventLogMigration(this IHost host)
    //     => host.AddOrmModule<IntegrationEventLogContext>((_, _) => { });
}
