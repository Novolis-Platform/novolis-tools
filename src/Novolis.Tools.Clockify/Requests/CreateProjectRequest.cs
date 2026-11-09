using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Requests;

/// <summary>Body for creating a project.</summary>
public sealed class CreateProjectRequest
{
    /// <summary>Project name (required).</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>Optional client id.</summary>
    [JsonPropertyName("clientId")]
    public string? ClientId { get; init; }

    /// <summary>Whether the project is billable.</summary>
    [JsonPropertyName("billable")]
    public bool? Billable { get; init; }

    /// <summary>Whether the project is public.</summary>
    [JsonPropertyName("isPublic")]
    public bool? IsPublic { get; init; }

    /// <summary>Hex color (#RRGGBB).</summary>
    [JsonPropertyName("color")]
    public string? Color { get; init; }

    /// <summary>Optional note.</summary>
    [JsonPropertyName("note")]
    public string? Note { get; init; }
}
