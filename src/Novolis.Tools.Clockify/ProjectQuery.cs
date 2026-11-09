namespace Novolis.Tools.Clockify;

/// <summary>Filters for listing projects.</summary>
public sealed class ProjectQuery
{
    /// <summary>Name search term.</summary>
    public string? Name { get; init; }

    /// <summary>When set, filter archived vs active projects.</summary>
    public bool? Archived { get; init; }

    /// <summary>1-based page number.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Page size.</summary>
    public int PageSize { get; init; } = 50;
}
