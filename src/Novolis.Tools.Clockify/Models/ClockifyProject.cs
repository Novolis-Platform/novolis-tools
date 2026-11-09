using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Models;

/// <summary>Clockify project.</summary>
public sealed class ClockifyProject
{
    /// <summary>Project id.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = "";

    /// <summary>Project name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Owning workspace id.</summary>
    [JsonPropertyName("workspaceId")]
    public string? WorkspaceId { get; init; }

    /// <summary>Linked client id when set.</summary>
    [JsonPropertyName("clientId")]
    public string? ClientId { get; init; }

    /// <summary>Linked client name when hydrated.</summary>
    [JsonPropertyName("clientName")]
    public string? ClientName { get; init; }

    /// <summary>Whether the project is billable by default.</summary>
    [JsonPropertyName("billable")]
    public bool? Billable { get; init; }

    /// <summary>Whether the project is public.</summary>
    [JsonPropertyName("public")]
    public bool? Public { get; init; }

    /// <summary>Whether the project is archived.</summary>
    [JsonPropertyName("archived")]
    public bool? Archived { get; init; }

    /// <summary>Hex color when set.</summary>
    [JsonPropertyName("color")]
    public string? Color { get; init; }

    /// <summary>Optional note.</summary>
    [JsonPropertyName("note")]
    public string? Note { get; init; }
}
