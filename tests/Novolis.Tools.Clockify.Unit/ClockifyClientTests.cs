using System.Net;
using System.Text;
using Novolis.Tools.Clockify;
using Novolis.Tools.Clockify.Requests;

namespace Novolis.Tools.Clockify.Unit;

public sealed class ClockifyClientTests
{
    [Test]
    public async Task GetUser_SendsApiKeyAndDeserializes()
    {
        HttpRequestMessage? seen = null;
        var handler = new ScriptedHandler(
            (request, _) =>
            {
                seen = request;
                return JsonResponse(
                    """
                    {"id":"u1","email":"a@b.c","name":"Ada","activeWorkspace":"w1","defaultWorkspace":"w1","status":"ACTIVE"}
                    """);
            });

        using var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.clockify.me/api/v1/"),
        };
        http.DefaultRequestHeaders.TryAddWithoutValidation("X-Api-Key", "test-key");
        using var client = new ClockifyClient(http);
        var user = await client.GetUserAsync();
        await Assert.That(seen).IsNotNull();
        await Assert.That(seen!.Method).IsEqualTo(HttpMethod.Get);
        await Assert.That(seen.RequestUri!.AbsolutePath).IsEqualTo("/api/v1/user");
        await Assert.That(seen.Headers.GetValues("X-Api-Key").Single()).IsEqualTo("test-key");
        await Assert.That(user.Id).IsEqualTo("u1");
        await Assert.That(user.Email).IsEqualTo("a@b.c");
        await Assert.That(user.ActiveWorkspace).IsEqualTo("w1");
    }

    [Test]
    public async Task CreateTimeEntry_OmitsNullEndForTimerStart()
    {
        string? body = null;
        var handler = new ScriptedHandler(
            async (request, cancellationToken) =>
            {
                body = await request.Content!.ReadAsStringAsync(cancellationToken);
                return JsonResponse(
                    """
                    {"id":"e1","description":"work","timeInterval":{"start":"2026-11-08T13:00:00Z","end":null},"workspaceId":"w1","userId":"u1"}
                    """);
            });

        using var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.clockify.me/api/v1/"),
        };
        using var client = new ClockifyClient(http);
        var entry = await client.CreateTimeEntryAsync(
            "w1",
            new CreateTimeEntryRequest
            {
                Start = "2026-11-08T13:00:00Z",
                Description = "work",
            });

        await Assert.That(entry.Id).IsEqualTo("e1");
        await Assert.That(body).IsNotNull();
        await Assert.That(body!).DoesNotContain("\"end\"");
        await Assert.That(body!).Contains("\"start\":\"2026-11-08T13:00:00Z\"");
    }

    [Test]
    public async Task ApiError_ThrowsWithStatusAndMessage()
    {
        var handler = new ScriptedHandler(
            (_, _) => JsonResponse("""{"message":"Unauthorized"}""", HttpStatusCode.Unauthorized));

        using var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.clockify.me/api/v1/"),
        };
        using var client = new ClockifyClient(http);
        ClockifyApiException? caught = null;
        try
        {
            await client.GetUserAsync();
        }
        catch (ClockifyApiException ex)
        {
            caught = ex;
        }

        await Assert.That(caught).IsNotNull();
        await Assert.That(caught!.StatusCode).IsEqualTo(401);
        await Assert.That(caught.Message).IsEqualTo("Unauthorized");
    }

    [Test]
    public async Task ResolveWorkspaceId_UsesPreferredThenUser()
    {
        var handler = new ScriptedHandler(
            (request, _) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("/user", StringComparison.Ordinal))
                {
                    return JsonResponse(
                        """
                        {"id":"u1","activeWorkspace":"active-w","defaultWorkspace":"default-w"}
                        """);
                }

                return JsonResponse("{}", HttpStatusCode.NotFound);
            });

        using var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.clockify.me/api/v1/"),
        };
        using var preferred = new ClockifyClient(http, preferredWorkspaceId: "preferred-w");
        await Assert.That(await preferred.ResolveWorkspaceIdAsync()).IsEqualTo("preferred-w");

        using var fromUser = new ClockifyClient(http);
        await Assert.That(await fromUser.ResolveWorkspaceIdAsync()).IsEqualTo("active-w");
    }

    static HttpResponseMessage JsonResponse(string json, HttpStatusCode status = HttpStatusCode.OK)
        => new(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

    sealed class ScriptedHandler : HttpMessageHandler
    {
        readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

        public ScriptedHandler(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> handler)
            : this((request, token) => Task.FromResult(handler(request, token)))
        {
        }

        public ScriptedHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => _handler(request, cancellationToken);
    }
}
