namespace Credora.Api.Contracts;

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages =>
        PageSize > 0 ? (int)(((long)TotalCount + PageSize - 1) / PageSize) : 0;
}

public sealed class PaginationQuery
{
    public const int DefaultPageSize = 25;
    public const int MaximumPageSize = 100;
    public const string InvalidMessage =
        "Page must be positive, pageSize must be between 1 and 100, and the page offset must be supported.";

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;
    public string? Search { get; init; }

    public long Offset => ((long)Page - 1) * PageSize;

    public bool IsValid =>
        Page >= 1 &&
        PageSize is >= 1 and <= MaximumPageSize &&
        Offset <= int.MaxValue;
}
