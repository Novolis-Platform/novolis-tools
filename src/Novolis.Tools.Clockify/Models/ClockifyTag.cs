using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Models;

/// <summary>Clockify tag.</summary>
public sealed class ClockifyTag
{
    /// <summary>Tag id.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = "";

    /// <summary>Tag name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Owning workspace id.</summary>
    [JsonPropertyName("workspaceId")]
    public string? WorkspaceId { get; init; }

    /// <summary>Whether the tag is archived.</summary>
    [JsonPropertyName("archived")]
    public bool? Archived { get; init; }
}
