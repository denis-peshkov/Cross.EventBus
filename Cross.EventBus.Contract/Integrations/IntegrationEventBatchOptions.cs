namespace Cross.EventBus.Contract.Integrations;

/// <summary>
/// Limits for accumulating integration events before invoking <see cref="IIntegrationEventBatchHandler{TIntegrationEvent}"/>.
/// </summary>
public class IntegrationEventBatchOptions
{
    /// <summary>
    /// Maximum events in one batch (default 10). Flush when reached.
    /// </summary>
    public int MessageLimit { get; set; } = 10;

    /// <summary>
    /// Maximum wait before flushing a partial batch (default 1s).
    /// </summary>
    public TimeSpan TimeLimit { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Max concurrent batch flushes for the same handler/group (default 1).
    /// </summary>
    public int ConcurrencyLimit { get; set; } = 1;

    /// <summary>
    /// Optional group key; events with different keys flush independently.
    /// Assigned from the typed <c>AddBatchHandler</c> overload when <c>GroupBy</c> is set.
    /// </summary>
    public Func<object, string>? GroupBy { get; set; }

    public void Validate()
    {
        if (MessageLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(MessageLimit), MessageLimit, "MessageLimit must be at least 1.");
        }

        if (TimeLimit <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(TimeLimit), TimeLimit, "TimeLimit must be positive.");
        }

        if (ConcurrencyLimit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(ConcurrencyLimit), ConcurrencyLimit, "ConcurrencyLimit must be at least 1.");
        }
    }
}
