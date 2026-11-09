using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Models;

/// <summary>Time interval attached to a time entry.</summary>
public sealed class ClockifyTimeInterval
{
    /// <summary>Inclusive start instant.</summary>
    [JsonPropertyName("start")]
    public DateTimeOffset? Start { get; init; }

    /// <summary>Exclusive end instant; null while a timer is running.</summary>
    [JsonPropertyName("end")]
    public DateTimeOffset? End { get; init; }

    /// <summary>ISO-8601 duration string when provided by Clockify.</summary>
    [JsonPropertyName("duration")]
    public string? Duration { get; init; }
}
