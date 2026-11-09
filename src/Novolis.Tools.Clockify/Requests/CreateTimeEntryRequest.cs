using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Requests;

/// <summary>Body for creating a time entry or starting a timer.</summary>
public sealed class CreateTimeEntryRequest
{
    /// <summary>UTC start instant (required).</summary>
    [JsonPropertyName("start")]
    public required string Start { get; init; }

    /// <summary>UTC end instant; omit or null to start a running timer.</summary>
    [JsonPropertyName("end")]
    public string? End { get; init; }

    /// <summary>Description text.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }

    /// <summary>Project id.</summary>
    [JsonPropertyName("projectId")]
    public string? ProjectId { get; init; }

    /// <summary>Task id.</summary>
    [JsonPropertyName("taskId")]
    public string? TaskId { get; init; }

    /// <summary>Tag ids.</summary>
    [JsonPropertyName("tagIds")]
    public IReadOnlyList<string>? TagIds { get; init; }

    /// <summary>Whether the entry is billable.</summary>
    [JsonPropertyName("billable")]
    public bool? Billable { get; init; }

    /// <summary>Entry type (<c>REGULAR</c> or <c>BREAK</c>).</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }
}
