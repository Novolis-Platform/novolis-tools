using System.Text.Json;
using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify;

/// <summary>Shared JSON options for Clockify request/response payloads.</summary>
public static class ClockifyJson
{
    /// <summary>Serializer options used by <see cref="ClockifyClient"/>.</summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = false,
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
