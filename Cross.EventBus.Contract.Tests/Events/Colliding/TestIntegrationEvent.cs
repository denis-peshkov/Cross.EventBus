namespace Cross.EventBus.Contract.Tests.Events.Colliding;

/// <summary>
/// Same short name as <see cref="Events.TestIntegrationEvent"/> — used to assert GetEventKey collision handling.
/// </summary>
public record TestIntegrationEvent : IntegrationEvent;
