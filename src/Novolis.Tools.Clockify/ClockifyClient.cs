using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Novolis.Tools.Clockify.Models;
using Novolis.Tools.Clockify.Requests;

namespace Novolis.Tools.Clockify;

/// <summary>Typed Clockify REST API client.</summary>
public sealed class ClockifyClient : IDisposable
{
    readonly HttpClient _http;
    readonly bool _ownsHttp;
    readonly string? _preferredWorkspaceId;
    ClockifyUser? _cachedUser;

    /// <summary>Creates a client that owns its <see cref="HttpClient"/>.</summary>
    public ClockifyClient(ClockifyClientOptions options)
        : this(CreateHttpClient(options), ownsHttp: true, options.PreferredWorkspaceId)
    {
    }

    /// <summary>Creates a client around an existing <see cref="HttpClient"/> (for tests).</summary>
    public ClockifyClient(HttpClient http, string? preferredWorkspaceId = null, bool ownsHttp = false)
        : this(http, ownsHttp, preferredWorkspaceId)
    {
    }

    ClockifyClient(HttpClient http, bool ownsHttp, string? preferredWorkspaceId)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _ownsHttp = ownsHttp;
        _preferredWorkspaceId = string.IsNullOrWhiteSpace(preferredWorkspaceId)
            ? null
            : preferredWorkspaceId.Trim();
    }

    /// <summary>Disposes the owned <see cref="HttpClient"/> when applicable.</summary>
    public void Dispose()
    {
        if (_ownsHttp)
            _http.Dispose();
    }

    /// <summary>GET /user</summary>
    public async Task<ClockifyUser> GetUserAsync(CancellationToken cancellationToken = default)
    {
        _cachedUser ??= await GetAsync<ClockifyUser>("user", cancellationToken).ConfigureAwait(false);
        return _cachedUser;
    }

    /// <summary>Resolves workspace id from options, environment preference, or the user's active workspace.</summary>
    public async Task<string> ResolveWorkspaceIdAsync(
        string? workspaceId = null,
        CancellationToken cancellationToken = default)
    {
        var explicitId = ClockifyAuth.ResolveWorkspaceId(workspaceId) ?? _preferredWorkspaceId;
        if (!string.IsNullOrWhiteSpace(explicitId))
            return explicitId;

        var user = await GetUserAsync(cancellationToken).ConfigureAwait(false);
        var resolved = user.ActiveWorkspace ?? user.DefaultWorkspace;
        if (string.IsNullOrWhiteSpace(resolved))
        {
            throw new ClockifyAuthException(
                "No workspace id available. Pass --workspace, set "
                + ClockifyAuth.WorkspaceEnvironmentVariable
                + ", or ensure the API user has an active workspace.");
        }

        return resolved;
    }

    /// <summary>GET /workspaces</summary>
    public Task<IReadOnlyList<ClockifyWorkspace>> GetWorkspacesAsync(
        CancellationToken cancellationToken = default)
        => GetListAsync<ClockifyWorkspace>("workspaces", cancellationToken);

    /// <summary>GET /workspaces/{workspaceId}</summary>
    public Task<ClockifyWorkspace> GetWorkspaceAsync(
        string workspaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        return GetAsync<ClockifyWorkspace>($"workspaces/{Uri.EscapeDataString(workspaceId)}", cancellationToken);
    }

    /// <summary>GET /workspaces/{workspaceId}/projects</summary>
    public Task<IReadOnlyList<ClockifyProject>> GetProjectsAsync(
        string workspaceId,
        ProjectQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        query ??= new ProjectQuery();
        var path = new StringBuilder($"workspaces/{Uri.EscapeDataString(workspaceId)}/projects");
        AppendQuery(path, "name", query.Name);
        if (query.Archived is { } archived)
            AppendQuery(path, "archived", archived ? "true" : "false");
        AppendQuery(path, "page", query.Page.ToString());
        AppendQuery(path, "page-size", query.PageSize.ToString());
        return GetListAsync<ClockifyProject>(path.ToString(), cancellationToken);
    }

    /// <summary>GET /workspaces/{workspaceId}/projects/{projectId}</summary>
    public Task<ClockifyProject> GetProjectAsync(
        string workspaceId,
        string projectId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectId);
        return GetAsync<ClockifyProject>(
            $"workspaces/{Uri.EscapeDataString(workspaceId)}/projects/{Uri.EscapeDataString(projectId)}",
            cancellationToken);
    }

    /// <summary>POST /workspaces/{workspaceId}/projects</summary>
    public Task<ClockifyProject> CreateProjectAsync(
        string workspaceId,
        CreateProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentNullException.ThrowIfNull(request);
        return PostAsync<CreateProjectRequest, ClockifyProject>(
            $"workspaces/{Uri.EscapeDataString(workspaceId)}/projects",
            request,
            cancellationToken);
    }

    /// <summary>GET /workspaces/{workspaceId}/clients</summary>
    public Task<IReadOnlyList<ClockifyCustomer>> GetCustomersAsync(
        string workspaceId,
        int page = 1,
        int pageSize = 50,
        bool? archived = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        var path = new StringBuilder($"workspaces/{Uri.EscapeDataString(workspaceId)}/clients");
        AppendQuery(path, "page", page.ToString());
        AppendQuery(path, "page-size", pageSize.ToString());
        if (archived is { } value)
            AppendQuery(path, "archived", value ? "true" : "false");
        return GetListAsync<ClockifyCustomer>(path.ToString(), cancellationToken);
    }

    /// <summary>POST /workspaces/{workspaceId}/clients</summary>
    public Task<ClockifyCustomer> CreateCustomerAsync(
        string workspaceId,
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentNullException.ThrowIfNull(request);
        return PostAsync<CreateCustomerRequest, ClockifyCustomer>(
            $"workspaces/{Uri.EscapeDataString(workspaceId)}/clients",
            request,
            cancellationToken);
    }

    /// <summary>GET /workspaces/{workspaceId}/tags</summary>
    public Task<IReadOnlyList<ClockifyTag>> GetTagsAsync(
        string workspaceId,
        int page = 1,
        int pageSize = 50,
        bool? archived = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        var path = new StringBuilder($"workspaces/{Uri.EscapeDataString(workspaceId)}/tags");
        AppendQuery(path, "page", page.ToString());
        AppendQuery(path, "page-size", pageSize.ToString());
        if (archived is { } value)
            AppendQuery(path, "archived", value ? "true" : "false");
        return GetListAsync<ClockifyTag>(path.ToString(), cancellationToken);
    }

    /// <summary>POST /workspaces/{workspaceId}/tags</summary>
    public Task<ClockifyTag> CreateTagAsync(
        string workspaceId,
        CreateTagRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentNullException.ThrowIfNull(request);
        return PostAsync<CreateTagRequest, ClockifyTag>(
            $"workspaces/{Uri.EscapeDataString(workspaceId)}/tags",
            request,
            cancellationToken);
    }

    /// <summary>GET /workspaces/{workspaceId}/user/{userId}/time-entries</summary>
    public Task<IReadOnlyList<ClockifyTimeEntry>> GetTimeEntriesAsync(
        string workspaceId,
        string userId,
        TimeEntryQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        query ??= new TimeEntryQuery();
        var path = new StringBuilder(
            $"workspaces/{Uri.EscapeDataString(workspaceId)}/user/{Uri.EscapeDataString(userId)}/time-entries");
        AppendQuery(path, "description", query.Description);
        AppendQuery(path, "start", query.Start);
        AppendQuery(path, "end", query.End);
        AppendQuery(path, "project", query.ProjectId);
        AppendQuery(path, "task", query.TaskId);
        if (query.TagIds is { Count: > 0 } tags)
        {
            foreach (var tag in tags)
                AppendQuery(path, "tags", tag);
        }

        if (query.InProgress is { } inProgress)
            AppendQuery(path, "in-progress", inProgress ? "true" : "false");
        if (query.Hydrated)
            AppendQuery(path, "hydrated", "true");
        AppendQuery(path, "page", query.Page.ToString());
        AppendQuery(path, "page-size", query.PageSize.ToString());
        return GetListAsync<ClockifyTimeEntry>(path.ToString(), cancellationToken);
    }

    /// <summary>GET /workspaces/{workspaceId}/time-entries/{id}</summary>
    public Task<ClockifyTimeEntry> GetTimeEntryAsync(
        string workspaceId,
        string entryId,
        bool hydrated = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryId);
        var path = new StringBuilder(
            $"workspaces/{Uri.EscapeDataString(workspaceId)}/time-entries/{Uri.EscapeDataString(entryId)}");
        if (hydrated)
            AppendQuery(path, "hydrated", "true");
        return GetAsync<ClockifyTimeEntry>(path.ToString(), cancellationToken);
    }

    /// <summary>POST /workspaces/{workspaceId}/time-entries</summary>
    public Task<ClockifyTimeEntry> CreateTimeEntryAsync(
        string workspaceId,
        CreateTimeEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentNullException.ThrowIfNull(request);
        return PostAsync<CreateTimeEntryRequest, ClockifyTimeEntry>(
            $"workspaces/{Uri.EscapeDataString(workspaceId)}/time-entries",
            request,
            cancellationToken);
    }

    /// <summary>PUT /workspaces/{workspaceId}/time-entries/{id}</summary>
    public Task<ClockifyTimeEntry> UpdateTimeEntryAsync(
        string workspaceId,
        string entryId,
        UpdateTimeEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryId);
        ArgumentNullException.ThrowIfNull(request);
        return PutAsync<UpdateTimeEntryRequest, ClockifyTimeEntry>(
            $"workspaces/{Uri.EscapeDataString(workspaceId)}/time-entries/{Uri.EscapeDataString(entryId)}",
            request,
            cancellationToken);
    }

    /// <summary>DELETE /workspaces/{workspaceId}/time-entries/{id}</summary>
    public async Task DeleteTimeEntryAsync(
        string workspaceId,
        string entryId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryId);
        using var response = await _http
            .DeleteAsync(
                $"workspaces/{Uri.EscapeDataString(workspaceId)}/time-entries/{Uri.EscapeDataString(entryId)}",
                cancellationToken)
            .ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>PATCH /workspaces/{workspaceId}/user/{userId}/time-entries</summary>
    public Task<ClockifyTimeEntry> StopTimerAsync(
        string workspaceId,
        string userId,
        StopTimerRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentNullException.ThrowIfNull(request);
        return PatchAsync<StopTimerRequest, ClockifyTimeEntry>(
            $"workspaces/{Uri.EscapeDataString(workspaceId)}/user/{Uri.EscapeDataString(userId)}/time-entries",
            request,
            cancellationToken);
    }

    static HttpClient CreateHttpClient(ClockifyClientOptions options)
    {
        var http = new HttpClient
        {
            BaseAddress = EnsureTrailingSlash(options.BaseUrl),
            Timeout = TimeSpan.FromSeconds(60),
        };
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        http.DefaultRequestHeaders.TryAddWithoutValidation("X-Api-Key", options.ApiKey);
        return http;
    }

    static Uri EnsureTrailingSlash(Uri baseUrl)
    {
        var text = baseUrl.AbsoluteUri.TrimEnd('/') + "/";
        return new Uri(text, UriKind.Absolute);
    }

    async Task<T> GetAsync<T>(string relativePath, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync(relativePath, cancellationToken).ConfigureAwait(false);
        return await ReadAsync<T>(response, cancellationToken).ConfigureAwait(false);
    }

    async Task<IReadOnlyList<T>> GetListAsync<T>(string relativePath, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync(relativePath, cancellationToken).ConfigureAwait(false);
        var list = await ReadAsync<List<T>>(response, cancellationToken).ConfigureAwait(false);
        return list ?? [];
    }

    async Task<TResponse> PostAsync<TRequest, TResponse>(
        string relativePath,
        TRequest body,
        CancellationToken cancellationToken)
    {
        using var response = await _http
            .PostAsJsonAsync(relativePath, body, ClockifyJson.Options, cancellationToken)
            .ConfigureAwait(false);
        return await ReadAsync<TResponse>(response, cancellationToken).ConfigureAwait(false);
    }

    async Task<TResponse> PutAsync<TRequest, TResponse>(
        string relativePath,
        TRequest body,
        CancellationToken cancellationToken)
    {
        using var response = await _http
            .PutAsJsonAsync(relativePath, body, ClockifyJson.Options, cancellationToken)
            .ConfigureAwait(false);
        return await ReadAsync<TResponse>(response, cancellationToken).ConfigureAwait(false);
    }

    async Task<TResponse> PatchAsync<TRequest, TResponse>(
        string relativePath,
        TRequest body,
        CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(body, options: ClockifyJson.Options);
        using var request = new HttpRequestMessage(HttpMethod.Patch, relativePath) { Content = content };
        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        return await ReadAsync<TResponse>(response, cancellationToken).ConfigureAwait(false);
    }

    static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        if (response.Content.Headers.ContentLength == 0)
            throw new ClockifyApiException((int)response.StatusCode, "Clockify returned an empty body.");

        var value = await response.Content
            .ReadFromJsonAsync<T>(ClockifyJson.Options, cancellationToken)
            .ConfigureAwait(false);
        return value
               ?? throw new ClockifyApiException((int)response.StatusCode, "Clockify returned a null JSON body.");
    }

    static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        string? body = null;
        try
        {
            body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Keep body null; status alone is enough for the exception.
        }

        var message = ExtractErrorMessage(body)
                      ?? $"Clockify API request failed with HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).";
        throw new ClockifyApiException((int)response.StatusCode, message, body);
    }

    static string? ExtractErrorMessage(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (document.RootElement.TryGetProperty("message", out var message)
                    && message.ValueKind == JsonValueKind.String)
                {
                    return message.GetString();
                }

                if (document.RootElement.TryGetProperty("error", out var error))
                {
                    if (error.ValueKind == JsonValueKind.String)
                        return error.GetString();
                    if (error.ValueKind == JsonValueKind.Object
                        && error.TryGetProperty("message", out var nested)
                        && nested.ValueKind == JsonValueKind.String)
                    {
                        return nested.GetString();
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Fall through to truncated raw body.
        }

        var trimmed = body.Trim();
        return trimmed.Length <= 400 ? trimmed : trimmed[..400] + "…";
    }

    static void AppendQuery(StringBuilder path, string name, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        var text = path.ToString();
        path.Append(text.Contains('?', StringComparison.Ordinal) ? '&' : '?');
        path.Append(Uri.EscapeDataString(name));
        path.Append('=');
        path.Append(Uri.EscapeDataString(value));
    }
}
