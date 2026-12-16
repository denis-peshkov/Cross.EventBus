namespace Cross.EventBus.Contract.Tests.Extensions;

[TestFixture]
public class EventBusRetryPoliciesTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public async Task CreateProcessRetryPolicy_ShouldRetry_OnException()
    {
        var logger = new Mock<ILogger>();
        var policy = EventBusRetryPolicies.CreateProcessRetryPolicy(
            logger.Object,
            serviceName: "test-service",
            retryCount: 2,
            sleepDurationProvider: _ => TimeSpan.Zero);
        var attempts = 0;

        await policy.ExecuteAndCaptureAsync(
            async (ctx) =>
            {
                attempts++;
                if (attempts < 3)
                {
                    throw new InvalidOperationException("transient");
                }

                await Task.CompletedTask;
            },
            new Context
            {
                [EventBusRetryPolicies.EventNameKey] = "TestEvent",
                [EventBusRetryPolicies.HandlerTypeNameKey] = "TestHandler",
            });

        attempts.Should().Be(3);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void DefaultSleepDuration_ShouldGrowExponentially()
    {
        EventBusRetryPolicies.DefaultSleepDuration(1).Should().Be(TimeSpan.FromSeconds(2));
        EventBusRetryPolicies.DefaultSleepDuration(2).Should().Be(TimeSpan.FromSeconds(4));
        EventBusRetryPolicies.DefaultSleepDuration(3).Should().Be(TimeSpan.FromSeconds(8));
    }
}
