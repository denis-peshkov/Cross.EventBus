namespace Cross.EventBus.Providers.AzureServiceBus.Services;

/// <summary>
/// Mockable façade over Azure Service Bus admin + messaging SDK types.
/// </summary>
public interface IAzureServiceBusBroker
{
    Task SendAsync(string topicName, ServiceBusMessage message);

    Task<bool> TopicExistsAsync(string topicName);

    Task CreateTopicAsync(string topicName);

    Task<bool> SubscriptionExistsAsync(string topicName, string subscriptionName);

    Task CreateSubscriptionAsync(string topicName, string subscriptionName, string falseFilterRuleName);

    Task CreateSubjectRuleAsync(string topicName, string subscriptionName, string ruleName, string subject);

    Task DeleteRuleAsync(string topicName, string subscriptionName, string ruleName);

    IAzureServiceBusMessageProcessor CreateProcessor(string topicName, string subscriptionName);
}
