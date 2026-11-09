using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Requests;

/// <summary>Body for stopping the currently running timer.</summary>
public sealed class StopTimerRequest
{
    /// <summary>UTC end instant.</summary>
    [JsonPropertyName("end")]
    public required string End { get; init; }
}
