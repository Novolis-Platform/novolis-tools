using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Models;

/// <summary>Clockify workspace.</summary>
public sealed class ClockifyWorkspace
{
    /// <summary>Workspace id.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = "";

    /// <summary>Workspace name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Workspace image URL when present.</summary>
    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; init; }
}
