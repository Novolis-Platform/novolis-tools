namespace Novolis.Tools.Clockify;

/// <summary>Thrown when Clockify credentials or connection defaults cannot be resolved.</summary>
public sealed class ClockifyAuthException : Exception
{
    /// <summary>Creates an auth/config failure.</summary>
    public ClockifyAuthException(string message)
        : base(message)
    {
    }
}
