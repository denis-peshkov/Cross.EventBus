namespace Cross.EventBus.Contract.Formatters;

/// <summary>
/// Formats event and <c>SubscriptionClientName</c> as PascalCase and joins them (default separator <c>.</c>).
/// </summary>
public sealed class PascalCaseEndpointNameFormatter : IEndpointNameFormatter
{
    private readonly string? _prefix;
    private readonly string? _suffix;
    private readonly string _separator;

    public PascalCaseEndpointNameFormatter(string? prefix = null, string? suffix = null, string separator = ".")
    {
        _prefix = string.IsNullOrWhiteSpace(prefix) ? null : prefix.Trim();
        _suffix = string.IsNullOrWhiteSpace(suffix) ? null : suffix.Trim();
        _separator = string.IsNullOrEmpty(separator) ? "." : separator;
    }

    public string Format(string eventName, string? subscriptionClientName)
    {
        var name = ToPascalCase(eventName);
        if (!string.IsNullOrWhiteSpace(subscriptionClientName))
        {
            name = $"{name}{_separator}{ToPascalCase(subscriptionClientName)}";
        }

        if (_prefix != null)
        {
            name = $"{ToPascalCase(_prefix)}{_separator}{name}";
        }

        if (_suffix != null)
        {
            name = $"{name}{_separator}{ToPascalCase(_suffix)}";
        }

        return name;
    }

    private static string ToPascalCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        value = value.Trim();
        var hasSeparators = value.IndexOfAny(new[] { '-', '_', '.', ' ' }) >= 0;
        if (!hasSeparators)
        {
            return char.ToUpperInvariant(value[0]) + value.Substring(1);
        }

        var parts = value.Split(new[] { '-', '_', '.', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var builder = new StringBuilder(value.Length);
        foreach (var part in parts)
        {
            builder.Append(char.ToUpperInvariant(part[0]));
            if (part.Length > 1)
            {
                builder.Append(part.Substring(1).ToLowerInvariant());
            }
        }

        return builder.ToString();
    }
}
