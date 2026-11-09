namespace Novolis.Tools.Clockify.Cli;

/// <summary>Machine-readable command description for agents.</summary>
internal sealed record CommandSpec(
    string Name,
    string Synopsis,
    string Usage,
    IReadOnlyList<string> Args,
    IReadOnlyList<string> Options,
    bool Mutates);
