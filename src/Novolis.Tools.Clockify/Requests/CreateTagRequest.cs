using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Requests;

/// <summary>Body for creating a tag.</summary>
public sealed class CreateTagRequest
{
    /// <summary>Tag name (required).</summary>
    [JsonPropertyName("name")]
    public required string Name { get; init; }
}
