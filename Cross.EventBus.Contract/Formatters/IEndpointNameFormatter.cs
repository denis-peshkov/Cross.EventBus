namespace Cross.EventBus.Contract.Formatters;

/// <summary>
/// Formats broker consumer endpoint names (RabbitMQ queue / Azure Service Bus subscription).
/// </summary>
public interface IEndpointNameFormatter
{
    /// <summary>
    /// Builds the endpoint name for <paramref name="eventName"/> and optional <paramref name="subscriptionClientName"/>.
    /// </summary>
    string Format(string eventName, string? subscriptionClientName);
}
