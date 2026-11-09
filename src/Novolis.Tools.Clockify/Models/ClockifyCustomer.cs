using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Models;

/// <summary>Clockify client (customer) entity.</summary>
public sealed class ClockifyCustomer
{
    /// <summary>Client id.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = "";

    /// <summary>Client name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Owning workspace id.</summary>
    [JsonPropertyName("workspaceId")]
    public string? WorkspaceId { get; init; }

    /// <summary>Email when set.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Optional note.</summary>
    [JsonPropertyName("note")]
    public string? Note { get; init; }

    /// <summary>Whether the client is archived.</summary>
    [JsonPropertyName("archived")]
    public bool? Archived { get; init; }
}
