namespace Cross.EventBus.Providers.AzureServiceBus.Tests.Services;

[TestFixture]
public class AzureServiceBusEventBusPublishRetryTests
{
    private static Context CreateContext() => new()
    {
        ["integrationEvent"] = new TestIntegrationEvent(),
        ["eventName"] = nameof(TestIntegrationEvent),
    };

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task CreatePublishRetryPolicy_ShouldRetry_OnTimeoutException()
    {
        var logger = new Mock<ILogger>();
        var policy = AzureServiceBusEventBus.CreatePublishRetryPolicy(logger.Object, retryCount: 2, sleepDurationProvider: _ => TimeSpan.Zero);
        var attempts = 0;

        await policy.ExecuteAsync(
            async (ctx) =>
            {
                attempts++;
                if (attempts < 3)
                {
                    throw new TimeoutException("transient");
                }

                await Task.CompletedTask;
            },
            CreateContext());

        attempts.Should().Be(3);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task CreatePublishRetryPolicy_ShouldRetry_OnTransientServiceBusException()
    {
        var logger = new Mock<ILogger>();
        var policy = AzureServiceBusEventBus.CreatePublishRetryPolicy(logger.Object, retryCount: 2, sleepDurationProvider: _ => TimeSpan.Zero);
        var attempts = 0;

        await policy.ExecuteAsync(
            async (ctx) =>
            {
                attempts++;
                if (attempts < 3)
                {
                    throw new ServiceBusException(isTransient: true, message: "transient", entityName: "topic", reason: ServiceBusFailureReason.ServiceTimeout);
                }

                await Task.CompletedTask;
            },
            CreateContext());

        attempts.Should().Be(3);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task CreatePublishRetryPolicy_ShouldNotRetry_OnNonTransientServiceBusException()
    {
        var logger = new Mock<ILogger>();
        var policy = AzureServiceBusEventBus.CreatePublishRetryPolicy(logger.Object, retryCount: 2, sleepDurationProvider: _ => TimeSpan.Zero);
        var attempts = 0;

        var act = async () => await policy.ExecuteAsync(
            async (ctx) =>
            {
                attempts++;
                await Task.CompletedTask;
                throw new ServiceBusException(isTransient: false, message: "fatal", entityName: "topic", reason: ServiceBusFailureReason.MessageSizeExceeded);
            },
            CreateContext());

        await act.Should().ThrowAsync<ServiceBusException>();
        attempts.Should().Be(1);
    }
}
