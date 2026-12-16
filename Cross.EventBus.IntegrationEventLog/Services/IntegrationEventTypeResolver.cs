namespace Cross.EventBus.IntegrationEventLog.Services;

/// <summary>
/// Resolves CLR types for outbox deserialization. Prefers stored FullName, then short name
/// among types assignable to <see cref="IntegrationEvent"/> (not name-suffix heuristics).
/// </summary>
internal static class IntegrationEventTypeResolver
{
    public static Type? Resolve(string? eventTypeName, string? eventTypeShortName)
    {
        if (!string.IsNullOrWhiteSpace(eventTypeName))
        {
            var byFullName = ResolveByFullName(eventTypeName);
            if (byFullName != null)
            {
                return byFullName;
            }
        }

        if (string.IsNullOrWhiteSpace(eventTypeShortName))
        {
            return null;
        }

        return ResolveByShortName(eventTypeShortName);
    }

    private static Type? ResolveByFullName(string eventTypeName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type? type;
            try
            {
                type = assembly.GetType(eventTypeName, throwOnError: false, ignoreCase: false);
            }
            catch (ReflectionTypeLoadException)
            {
                continue;
            }

            if (IsConcreteIntegrationEvent(type))
            {
                return type;
            }
        }

        return null;
    }

    private static Type? ResolveByShortName(string eventTypeShortName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.OfType<Type>().ToArray();
            }

            var match = types.FirstOrDefault(t =>
                t.Name == eventTypeShortName && IsConcreteIntegrationEvent(t));
            if (match != null)
            {
                return match;
            }
        }

        return null;
    }

    private static bool IsConcreteIntegrationEvent(Type? type)
        => type is { IsAbstract: false, IsInterface: false }
           && typeof(IntegrationEvent).IsAssignableFrom(type);
}
