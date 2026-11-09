using Novolis.Tools.Clockify;
using Novolis.Tools.Clockify.Models;
using Novolis.Tools.Cli;

namespace Novolis.Tools.Clockify.Cli;

/// <summary>Creates a Clockify client from global CLI options.</summary>
internal sealed class CliSession : IDisposable
{
    CliSession(ClockifyClient client, bool json)
    {
        Client = client;
        Json = json;
    }

    public ClockifyClient Client { get; }

    public bool Json { get; }

    public void Dispose() => Client.Dispose();

    public static CliSession Open(string? apiKey, string? baseUrl, string? workspaceId, bool json)
    {
        var key = ClockifyAuth.ResolveApiKey(apiKey);
        var url = ClockifyAuth.ResolveBaseUrl(baseUrl);
        var preferredWorkspace = ClockifyAuth.ResolveWorkspaceId(workspaceId);
        var client = new ClockifyClient(new ClockifyClientOptions(key, url)
        {
            PreferredWorkspaceId = preferredWorkspace,
        });
        return new CliSession(client, json);
    }

    public Task<string> WorkspaceAsync(string? workspaceId, CancellationToken cancellationToken)
        => Client.ResolveWorkspaceIdAsync(workspaceId, cancellationToken);

    public async Task<(string WorkspaceId, ClockifyUser User)> WorkspaceAndUserAsync(
        string? workspaceId,
        CancellationToken cancellationToken)
    {
        var user = await Client.GetUserAsync(cancellationToken).ConfigureAwait(false);
        var workspace = await Client.ResolveWorkspaceIdAsync(workspaceId, cancellationToken)
            .ConfigureAwait(false);
        return (workspace, user);
    }

    public static async Task<int> RunAsync(
        string? apiKey,
        string? baseUrl,
        string? workspaceId,
        bool json,
        Func<CliSession, CancellationToken, Task<int>> action,
        CancellationToken cancellationToken)
    {
        try
        {
            using var session = Open(apiKey, baseUrl, workspaceId, json);
            return await action(session, cancellationToken).ConfigureAwait(false);
        }
        catch (ClockifyAuthException ex)
        {
            return CliOutput.WriteFailure(json, "auth", ex.Message, exitCode: ExitCodes.Usage);
        }
        catch (FormatException ex)
        {
            return CliOutput.WriteFailure(json, "usage", ex.Message, exitCode: ExitCodes.Usage);
        }
        catch (ClockifyApiException ex)
        {
            return CliOutput.WriteFailure(json, "api", ex.Message, ex.StatusCode);
        }
        catch (HttpRequestException ex)
        {
            return CliOutput.WriteFailure(json, "network", ex.Message);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return CliOutput.WriteFailure(json, "timeout", "Clockify request timed out.");
        }
        catch (Exception ex)
        {
            return CliOutput.WriteFailure(json, "unexpected", ex.Message);
        }
    }
}
