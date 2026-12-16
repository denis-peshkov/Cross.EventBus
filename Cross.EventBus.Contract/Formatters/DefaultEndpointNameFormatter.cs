namespace Cross.EventBus.Contract.Formatters;

/// <summary>
/// Default convention: <c>{eventName}.{subscriptionClientName}</c>.
/// </summary>
public sealed class DefaultEndpointNameFormatter : IEndpointNameFormatter
{
    public static DefaultEndpointNameFormatter Instance { get; } = new DefaultEndpointNameFormatter();

    public string Format(string eventName, string? subscriptionClientName)
    {
        if (string.IsNullOrWhiteSpace(subscriptionClientName))
        {
            return eventName;
        }

        return $"{eventName}.{subscriptionClientName}";
    }
}
