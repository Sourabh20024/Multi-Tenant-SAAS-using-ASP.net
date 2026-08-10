namespace PGMS.Shared.Pagination;

/// <summary>
/// Standard paginated response wrapper.
/// All list/search endpoints must return this type.
/// </summary>
/// <typeparam name="T">Item type in the page.</typeparam>
public sealed class PaginatedList<T>
{
    public IReadOnlyList<T> Items { get; }
    public int PageNumber { get; }
    public int PageSize { get; }
    public int TotalCount { get; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;

    public PaginatedList(IReadOnlyList<T> items, int totalCount, int pageNumber, int pageSize)
    {
        Items = items;
        TotalCount = totalCount;
        PageNumber = pageNumber;
        PageSize = pageSize;
    }

    /// <summary>Creates an empty page (useful for default/fallback scenarios).</summary>
    public static PaginatedList<T> Empty(int pageNumber = 1, int pageSize = 10)
        => new([], 0, pageNumber, pageSize);
}
