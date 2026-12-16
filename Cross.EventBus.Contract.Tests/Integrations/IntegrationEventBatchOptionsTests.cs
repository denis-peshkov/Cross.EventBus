namespace Cross.EventBus.Contract.Tests.Integrations;

[TestFixture]
public class IntegrationEventBatchOptionsTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void Defaults_ShouldMatchDocumentedValues()
    {
        var options = new IntegrationEventBatchOptions();

        options.MessageLimit.Should().Be(10);
        options.TimeLimit.Should().Be(TimeSpan.FromSeconds(1));
        options.ConcurrencyLimit.Should().Be(1);
        options.GroupBy.Should().BeNull();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Validate_ShouldPass_WhenDefaultsUsed()
    {
        var act = () => new IntegrationEventBatchOptions().Validate();

        act.Should().NotThrow();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Validate_ShouldThrow_WhenMessageLimitBelowOne()
    {
        var options = new IntegrationEventBatchOptions { MessageLimit = 0 };

        var act = () => options.Validate();

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("MessageLimit");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Validate_ShouldThrow_WhenTimeLimitNotPositive()
    {
        var options = new IntegrationEventBatchOptions { TimeLimit = TimeSpan.Zero };

        var act = () => options.Validate();

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("TimeLimit");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Validate_ShouldThrow_WhenConcurrencyLimitBelowOne()
    {
        var options = new IntegrationEventBatchOptions { ConcurrencyLimit = 0 };

        var act = () => options.Validate();

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("ConcurrencyLimit");
    }
}
