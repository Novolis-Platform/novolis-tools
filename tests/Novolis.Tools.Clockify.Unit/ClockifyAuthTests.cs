using Novolis.Tools.Clockify;

namespace Novolis.Tools.Clockify.Unit;

[NotInParallel]
public sealed class ClockifyAuthTests
{
    [Test]
    public async Task ResolveApiKey_PrefersExplicitValueOverEnvironment()
    {
        var previous = Environment.GetEnvironmentVariable(ClockifyAuth.ApiKeyEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(ClockifyAuth.ApiKeyEnvironmentVariable, "from-env");
            await Assert.That(ClockifyAuth.ResolveApiKey("  from-cli  ")).IsEqualTo("from-cli");
            await Assert.That(ClockifyAuth.ResolveApiKey(null)).IsEqualTo("from-env");

            Environment.SetEnvironmentVariable(ClockifyAuth.ApiKeyEnvironmentVariable, null);
            await Assert.That(() => ClockifyAuth.ResolveApiKey(null)).Throws<ClockifyAuthException>();
        }
        finally
        {
            Environment.SetEnvironmentVariable(ClockifyAuth.ApiKeyEnvironmentVariable, previous);
        }
    }

    [Test]
    public async Task ResolveBaseUrl_DefaultsToGlobalApi()
    {
        var previous = Environment.GetEnvironmentVariable(ClockifyAuth.BaseUrlEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(ClockifyAuth.BaseUrlEnvironmentVariable, null);
            var uri = ClockifyAuth.ResolveBaseUrl(null);
            await Assert.That(uri.AbsoluteUri.TrimEnd('/')).IsEqualTo(ClockifyAuth.DefaultBaseUrl);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ClockifyAuth.BaseUrlEnvironmentVariable, previous);
        }
    }

    [Test]
    public async Task FormatUtc_UsesClockifyShape()
    {
        var instant = new DateTimeOffset(2026, 11, 8, 13, 5, 9, TimeSpan.Zero);
        await Assert.That(ClockifyTime.FormatUtc(instant)).IsEqualTo("2026-11-08T13:05:09Z");
    }
}
