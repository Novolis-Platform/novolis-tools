using System.Text.Json;
using Novolis.Tools.Cli;

namespace Novolis.Tools.Clockify.Cli;

/// <summary>Writes success and error payloads for humans and agents.</summary>
internal static class CliOutput
{
    public static void WriteSuccess(bool json, object payload, Action? humanWriter = null)
    {
        if (json)
        {
            Console.WriteLine(JsonSerializer.Serialize(WrapOk(payload), CliJson.Options));
            return;
        }

        if (humanWriter is not null)
        {
            humanWriter();
            return;
        }

        Console.WriteLine(JsonSerializer.Serialize(payload, CliJson.Options));
    }

    public static int WriteFailure(
        bool json,
        string error,
        string message,
        int statusCode = 0,
        int exitCode = ExitCodes.Failure)
    {
        var payload = new
        {
            ok = false,
            error,
            message,
            statusCode = statusCode == 0 ? (int?)null : statusCode,
        };

        if (json)
            Console.Error.WriteLine(JsonSerializer.Serialize(payload, CliJson.Options));
        else
            Console.Error.WriteLine($"error [{error}]: {message}");

        return exitCode;
    }

    static object WrapOk(object payload) => new { ok = true, data = payload };
}
