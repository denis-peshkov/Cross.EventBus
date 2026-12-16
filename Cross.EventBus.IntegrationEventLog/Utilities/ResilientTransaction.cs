﻿namespace Cross.EventBus.IntegrationEventLog.Utilities;

public class ResilientTransaction
{
    private readonly DbContext _context;

    private ResilientTransaction(DbContext context)
    {
        _context = context;
    }

    public static ResilientTransaction New(DbContext context)
        => new(context);

    public async Task ExecuteAsync(Func<Task> action)
    {
        // Use EF Core execution strategy when EnableRetryOnFailure is configured with an explicit transaction.
        // See: https://learn.microsoft.com/en-us/ef/core/miscellaneous/connection-resiliency
        var strategy = _context.Database.CreateExecutionStrategy();
        var attempt = 0;
        await strategy.ExecuteAsync(async () =>
            {
                // SaveChanges + rollback leaves entries Unchanged while the store has no committed row.
                if (attempt++ > 0)
                {
                    await RehydrateChangeTrackerAfterRollbackAsync(_context).ConfigureAwait(false);
                }

                var transaction = await _context.Database.BeginTransactionAsync().ConfigureAwait(false);
                await using (transaction.ConfigureAwait(false))
                {
                    await action().ConfigureAwait(false);
                    await transaction.CommitAsync().ConfigureAwait(false);
                }
            })
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Re-arms Unchanged entries after a rolled-back attempt so the next SaveChanges emits SQL again.
    /// </summary>
    internal static async Task RehydrateChangeTrackerAfterRollbackAsync(DbContext context)
    {
        foreach (var entry in context.ChangeTracker.Entries().ToList())
        {
            if (entry.State != EntityState.Unchanged)
            {
                continue;
            }

            var databaseValues = await entry.GetDatabaseValuesAsync().ConfigureAwait(false);
            if (databaseValues == null)
            {
                // Insert was rolled back — same entity instance / key is safe to insert again.
                entry.State = EntityState.Added;
                continue;
            }

            var hasDifference = entry.Properties.Any(property =>
                !Equals(property.CurrentValue, databaseValues[property.Metadata]));
            if (hasDifference)
            {
                // Update was rolled back — re-apply current values on retry.
                entry.State = EntityState.Modified;
            }
        }
    }
}
