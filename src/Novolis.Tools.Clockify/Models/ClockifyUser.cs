using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Models;

/// <summary>Authenticated Clockify user.</summary>
public sealed class ClockifyUser
{
    /// <summary>User id.</summary>
    [JsonPropertyName("id")]
    public string Id { get; init; } = "";

    /// <summary>Email address.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Display name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Active workspace id.</summary>
    [JsonPropertyName("activeWorkspace")]
    public string? ActiveWorkspace { get; init; }

    /// <summary>Default workspace id.</summary>
    [JsonPropertyName("defaultWorkspace")]
    public string? DefaultWorkspace { get; init; }

    /// <summary>Account status.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>Profile picture URL when present.</summary>
    [JsonPropertyName("profilePicture")]
    public string? ProfilePicture { get; init; }

    /// <summary>IANA time zone id when present.</summary>
    [JsonPropertyName("timeZone")]
    public string? TimeZone { get; init; }
}
