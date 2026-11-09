using System.Text.Json;
using System.Text.Json.Serialization;

namespace Novolis.Tools.Clockify.Cli;

/// <summary>JSON options for CLI stdout/stderr payloads.</summary>
internal static class CliJson
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
    };
}
