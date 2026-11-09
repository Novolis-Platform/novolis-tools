namespace Novolis.Tools.Clockify;

/// <summary>Filters for listing a user's time entries.</summary>
public sealed class TimeEntryQuery
{
    /// <summary>Description keyword filter.</summary>
    public string? Description { get; init; }

    /// <summary>Inclusive start filter (UTC ISO-8601).</summary>
    public string? Start { get; init; }

    /// <summary>Inclusive end filter (UTC ISO-8601).</summary>
    public string? End { get; init; }

    /// <summary>Project id filter.</summary>
    public string? ProjectId { get; init; }

    /// <summary>Task id filter.</summary>
    public string? TaskId { get; init; }

    /// <summary>Tag id filters.</summary>
    public IReadOnlyList<string>? TagIds { get; init; }

    /// <summary>When true, only in-progress entries.</summary>
    public bool? InProgress { get; init; }

    /// <summary>When true, hydrate project/task/tag details.</summary>
    public bool Hydrated { get; init; }

    /// <summary>1-based page number.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Page size (Clockify default is 50).</summary>
    public int PageSize { get; init; } = 50;
}
