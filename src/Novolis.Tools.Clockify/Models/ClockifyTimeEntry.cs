using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Models;

/// <summary>Clockify time entry.</summary>
public sealed class ClockifyTimeEntry
{
    /// <summary>Time entry id.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = "";

    /// <summary>Description text.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }

    /// <summary>User id.</summary>
    [JsonPropertyName("userId")]
    public string? UserId { get; init; }

    /// <summary>Workspace id.</summary>
    [JsonPropertyName("workspaceId")]
    public string? WorkspaceId { get; init; }

    /// <summary>Project id when set.</summary>
    [JsonPropertyName("projectId")]
    public string? ProjectId { get; init; }

    /// <summary>Task id when set.</summary>
    [JsonPropertyName("taskId")]
    public string? TaskId { get; init; }

    /// <summary>Tag ids when set.</summary>
    [JsonPropertyName("tagIds")]
    public IReadOnlyList<string>? TagIds { get; init; }

    /// <summary>Whether the entry is billable.</summary>
    [JsonPropertyName("billable")]
    public bool? Billable { get; init; }

    /// <summary>Entry type (<c>REGULAR</c> or <c>BREAK</c>).</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>Whether the entry is locked.</summary>
    [JsonPropertyName("isLocked")]
    public bool? IsLocked { get; init; }

    /// <summary>Start/end interval.</summary>
    [JsonPropertyName("timeInterval")]
    public ClockifyTimeInterval? TimeInterval { get; init; }

    /// <summary>Hydrated project name when requested.</summary>
    [JsonPropertyName("project")]
    public ClockifyProject? Project { get; init; }

    /// <summary>Hydrated tags when requested.</summary>
    [JsonPropertyName("tags")]
    public IReadOnlyList<ClockifyTag>? Tags { get; init; }
}
