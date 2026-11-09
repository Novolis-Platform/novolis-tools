namespace Novolis.Tools.Clockify;

/// <summary>Resolves Clockify API credentials and defaults from CLI and environment.</summary>
public static class ClockifyAuth
{
    /// <summary>Primary API key environment variable.</summary>
    public const string ApiKeyEnvironmentVariable = "CLOCKIFY_API_KEY";

    /// <summary>Optional workspace id environment variable.</summary>
    public const string WorkspaceEnvironmentVariable = "CLOCKIFY_WORKSPACE_ID";

    /// <summary>Optional API base URL environment variable (no trailing slash required).</summary>
    public const string BaseUrlEnvironmentVariable = "CLOCKIFY_BASE_URL";

    /// <summary>Default Clockify v1 API root.</summary>
    public const string DefaultBaseUrl = "https://api.clockify.me/api/v1";

    /// <summary>Resolves the API key from an explicit value or <see cref="ApiKeyEnvironmentVariable"/>.</summary>
    public static string ResolveApiKey(string? apiKey)
    {
        if (!string.IsNullOrWhiteSpace(apiKey))
            return apiKey.Trim();

        var fromEnv = Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(fromEnv))
            return fromEnv.Trim();

        throw new ClockifyAuthException(
            $"Missing Clockify API key. Pass --api-key or set {ApiKeyEnvironmentVariable}.");
    }

    /// <summary>Resolves an optional workspace id from CLI or environment.</summary>
    public static string? ResolveWorkspaceId(string? workspaceId)
    {
        if (!string.IsNullOrWhiteSpace(workspaceId))
            return workspaceId.Trim();

        var fromEnv = Environment.GetEnvironmentVariable(WorkspaceEnvironmentVariable);
        return string.IsNullOrWhiteSpace(fromEnv) ? null : fromEnv.Trim();
    }

    /// <summary>Resolves the API base URL from CLI, environment, or the global default.</summary>
    public static Uri ResolveBaseUrl(string? baseUrl)
    {
        var raw = !string.IsNullOrWhiteSpace(baseUrl)
            ? baseUrl.Trim()
            : Environment.GetEnvironmentVariable(BaseUrlEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(raw))
            raw = DefaultBaseUrl;

        raw = raw.TrimEnd('/');
        if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new ClockifyAuthException(
                $"Invalid Clockify base URL '{raw}'. Pass --base-url or set {BaseUrlEnvironmentVariable}.");
        }

        return uri;
    }
}
