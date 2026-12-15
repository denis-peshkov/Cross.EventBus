namespace Cross.EventBus.Contract.Formatters;

/// <summary>
/// Formats event and <c>SubscriptionClientName</c> as kebab-case and joins them (default separator <c>.</c>).
/// </summary>
public sealed class KebabCaseEndpointNameFormatter : IEndpointNameFormatter
{
    private readonly string? _prefix;
    private readonly string? _suffix;
    private readonly string _separator;

    public KebabCaseEndpointNameFormatter(string? prefix = null, string? suffix = null, string separator = ".")
    {
        _prefix = string.IsNullOrWhiteSpace(prefix) ? null : prefix.Trim();
        _suffix = string.IsNullOrWhiteSpace(suffix) ? null : suffix.Trim();
        _separator = string.IsNullOrEmpty(separator) ? "." : separator;
    }

    public string Format(string eventName, string? subscriptionClientName)
    {
        var name = ToKebabCase(eventName);
        if (!string.IsNullOrWhiteSpace(subscriptionClientName))
        {
            name = $"{name}{_separator}{ToKebabCase(subscriptionClientName)}";
        }

        if (_prefix != null)
        {
            name = $"{ToKebabCase(_prefix)}{_separator}{name}";
        }

        if (_suffix != null)
        {
            name = $"{name}{_separator}{ToKebabCase(_suffix)}";
        }

        return name;
    }

    private static string ToKebabCase(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var builder = new StringBuilder(value.Length + 8);
        for (var i = 0; i < value.Length; i++)
        {
            var character = value[i];
            if (char.IsUpper(character))
            {
                // Skip extra '-' when the previous char already emitted a separator (_/./space).
                if (i > 0 && builder[builder.Length - 1] != '-')
                {
                    builder.Append('-');
                }

                builder.Append(char.ToLowerInvariant(character));
            }
            else if (character == '_' || character == '.' || character == ' ')
            {
                if (builder.Length > 0 && builder[builder.Length - 1] != '-')
                {
                    builder.Append('-');
                }
            }
            else
            {
                builder.Append(character);
            }
        }

        return builder.ToString().Trim('-');
    }
}
