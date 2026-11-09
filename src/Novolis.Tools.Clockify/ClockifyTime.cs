using System.Globalization;

namespace Novolis.Tools.Clockify;

/// <summary>Clockify date/time formatting helpers.</summary>
public static class ClockifyTime
{
    /// <summary>Formats an instant as Clockify's UTC string (<c>yyyy-MM-ddTHH:mm:ssZ</c>).</summary>
    public static string FormatUtc(DateTimeOffset value)
    {
        return value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Parses a user-supplied instant. Accepts ISO-8601 / RFC3339 values.
    /// </summary>
    public static DateTimeOffset ParseInstant(string value, string optionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var parsed))
        {
            return parsed;
        }

        throw new FormatException(
            $"Invalid {optionName} '{value}'. Use ISO-8601 UTC, e.g. 2026-11-08T13:00:00Z.");
    }
}
