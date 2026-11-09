namespace Novolis.Tools.Clockify;

/// <summary>Thrown when the Clockify API returns an error response.</summary>
public sealed class ClockifyApiException : Exception
{
    /// <summary>Creates an API failure with HTTP status and optional response body.</summary>
    public ClockifyApiException(int statusCode, string message, string? responseBody = null)
        : base(message)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }

    /// <summary>HTTP status code from Clockify.</summary>
    public int StatusCode { get; }

    /// <summary>Raw response body when available.</summary>
    public string? ResponseBody { get; }
}
