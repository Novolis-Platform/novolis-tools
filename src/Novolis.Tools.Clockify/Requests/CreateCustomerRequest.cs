using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Requests;

/// <summary>Body for creating a Clockify client (customer).</summary>
public sealed class CreateCustomerRequest
{
    /// <summary>Client name (required).</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    /// <summary>Optional email.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Optional note.</summary>
    [JsonPropertyName("note")]
    public string? Note { get; init; }

    /// <summary>Optional address.</summary>
    [JsonPropertyName("address")]
    public string? Address { get; init; }
}
