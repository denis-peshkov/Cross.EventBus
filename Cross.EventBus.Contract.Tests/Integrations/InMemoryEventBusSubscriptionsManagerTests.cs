namespace Cross.EventBus.Contract.Tests.Integrations;

[TestFixture]
public class InMemoryEventBusSubscriptionsManagerTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void After_Creation_Should_Be_Empty()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();

        manager.IsEmpty.Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void After_One_Event_Subscription_Should_Contain_The_Event()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();

        manager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void After_All_Subscriptions_Are_Deleted_Event_Should_No_Longer_Exists()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();
        manager.RemoveSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();

        manager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeFalse();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Deleting_Last_Subscription_Should_Raise_On_Deleted_Event()
    {
        var raised = false;
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.OnEventRemoved += (_, _) => raised = true;
        manager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();
        manager.RemoveSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();

        raised.Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Get_Handlers_For_Event_Should_Return_All_Handlers()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();
        manager.AddSubscription<TestIntegrationEvent, TestIntegrationOtherEventHandler>();
        var handlers = manager.GetHandlersForEvent<TestIntegrationEvent>();

        handlers.Count().Should().Be(2);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Add_Duplicate_Handler_Should_Throw_ArgumentException()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();

        var act = () => manager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();

        act.Should().Throw<ArgumentException>()
            .WithParameterName("handlerType");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Add_Dynamic_Subscription_Should_Register_Dynamic_Handler()
    {
        const string eventName = "CustomDynamicEvent";
        var manager = new InMemoryEventBusSubscriptionsManager();

        manager.AddDynamicSubscription<TestDynamicIntegrationEventHandler>(eventName);

        manager.HasSubscriptionsForEvent(eventName).Should().BeTrue();
        var handler = manager.GetHandlersForEvent(eventName).Single();
        handler.IsDynamic.Should().BeTrue();
        handler.HandlerType.Should().Be(typeof(TestDynamicIntegrationEventHandler));
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Get_Handlers_For_Event_By_Name_Should_Return_Subscriptions()
    {
        const string eventName = "NamedEvent";
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.AddDynamicSubscription<TestDynamicIntegrationEventHandler>(eventName);

        var handlers = manager.GetHandlersForEvent(eventName);

        handlers.Should().ContainSingle();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void GetHandlersForEvent_ShouldReturnEmpty_WhenEventUnknown()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();

        manager.GetHandlersForEvent("Missing").Should().BeEmpty();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void GetHandlersForEvent_ShouldReturnSnapshot_IndependentOfLaterMutation()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();

        var snapshot = manager.GetHandlersForEvent<TestIntegrationEvent>().ToList();
        manager.AddSubscription<TestIntegrationEvent, TestIntegrationOtherEventHandler>();

        snapshot.Should().ContainSingle();
        manager.GetHandlersForEvent<TestIntegrationEvent>().Should().HaveCount(2);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Clear_Should_Remove_All_Subscriptions()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();
        manager.AddDynamicSubscription<TestDynamicIntegrationEventHandler>("AnotherEvent");

        manager.Clear();

        manager.IsEmpty.Should().BeTrue();
        manager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeFalse();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Clear_Should_Clear_EventTypes_For_Reuse()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();
        manager.GetEventTypeByName(nameof(TestIntegrationEvent)).Should().Be(typeof(TestIntegrationEvent));

        manager.Clear();

        manager.GetEventTypeByName(nameof(TestIntegrationEvent)).Should().BeNull();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Remove_Dynamic_Subscription_Should_Unregister_Handler()
    {
        const string eventName = "CustomDynamicEvent";
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.AddDynamicSubscription<TestDynamicIntegrationEventHandler>(eventName);

        manager.RemoveDynamicSubscription<TestDynamicIntegrationEventHandler>(eventName);

        manager.HasSubscriptionsForEvent(eventName).Should().BeFalse();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void GetEventTypeByName_ShouldReturnNull_WhenUnknown()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();

        manager.GetEventTypeByName("Missing").Should().BeNull();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void GetEventKey_ShouldUseClrTypeName_WithoutNamespace()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();

        manager.GetEventKey<TestIntegrationEvent>().Should().Be(nameof(TestIntegrationEvent));
        manager.GetEventKey<CollidingEvents.TestIntegrationEvent>().Should().Be(nameof(TestIntegrationEvent));
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddSubscription_ShouldThrow_WhenAnotherTypeSharesEventKey()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();

        var act = () => manager.AddSubscription<CollidingEvents.TestIntegrationEvent, CollidingEvents.CollidingTestIntegrationEventHandler>();

        act.Should().Throw<ArgumentException>()
            .WithParameterName("eventType")
            .WithMessage("*already used*");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddBatchSubscription_ShouldRegisterBatchHandler()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();
        var options = new IntegrationEventBatchOptions { MessageLimit = 3 };

        manager.AddBatchSubscription<TestIntegrationEvent, TestIntegrationEventBatchHandler>(options);

        manager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeTrue();
        var subscription = manager.GetHandlersForEvent<TestIntegrationEvent>().Single();
        subscription.IsBatch.Should().BeTrue();
        subscription.HandlerType.Should().Be(typeof(TestIntegrationEventBatchHandler));
        subscription.BatchOptions.Should().BeSameAs(options);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void RemoveBatchSubscription_ShouldUnregisterBatchHandler()
    {
        var manager = new InMemoryEventBusSubscriptionsManager();
        manager.AddBatchSubscription<TestIntegrationEvent, TestIntegrationEventBatchHandler>(
            new IntegrationEventBatchOptions { MessageLimit = 2 });

        manager.RemoveBatchSubscription<TestIntegrationEvent, TestIntegrationEventBatchHandler>();

        manager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeFalse();
    }
}

