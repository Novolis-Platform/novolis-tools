namespace Novolis.Tools.Clockify;

/// <summary>Construction options for <see cref="ClockifyClient"/>.</summary>
public sealed class ClockifyClientOptions
{
    /// <summary>Creates options with a required API key.</summary>
    public ClockifyClientOptions(string apiKey, Uri? baseUrl = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        ApiKey = apiKey.Trim();
        BaseUrl = baseUrl ?? new Uri(ClockifyAuth.DefaultBaseUrl);
    }

    /// <summary>Clockify personal API key (<c>X-Api-Key</c>).</summary>
    public string ApiKey { get; }

    /// <summary>API root, for example <c>https://api.clockify.me/api/v1</c>.</summary>
    public Uri BaseUrl { get; }

    /// <summary>Optional preferred workspace id used by helpers that resolve a default workspace.</summary>
    public string? PreferredWorkspaceId { get; init; }
}
