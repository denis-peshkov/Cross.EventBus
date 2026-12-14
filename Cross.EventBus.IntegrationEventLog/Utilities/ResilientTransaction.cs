namespace Cross.EventBus.IntegrationEventLog.Utilities;

public class ResilientTransaction
{
    private readonly DbContext _context;

    private ResilientTransaction(DbContext context)
    {
        _context = context;
    }

    public static ResilientTransaction New(DbContext context) => new(context);

    public async Task ExecuteAsync(Func<Task> action)
    {
        // Использование стратегии устойчивости EF Core при использовании нескольких DbContexts в явном методе BeginTransaction().
        // См.: https://docs.microsoft.com/en-us/ef/core/miscellaneous/connection-resiliency.
        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(
            async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();
                await action();
                await transaction.CommitAsync();
            });
    }
}
