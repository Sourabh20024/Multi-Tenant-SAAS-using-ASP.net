namespace PGMS.Shared.Pagination;

/// <summary>
/// Base request model for all paginated/filtered list queries.
/// All GetAll/Search queries must inherit from this.
/// </summary>
public abstract class PagedRequest
{
    private int _pageNumber = 1;
    private int _pageSize = 10;

    /// <summary>1-based page number. Defaults to 1.</summary>
    public int PageNumber
    {
        get => _pageNumber;
        set => _pageNumber = value < 1 ? 1 : value;
    }

    /// <summary>Number of items per page. Clamped between 1 and 100.</summary>
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? 1 : value > 100 ? 100 : value;
    }

    /// <summary>Optional full-text search term.</summary>
    public string? Search { get; set; }

    /// <summary>Column name to sort by. Validated by each query handler.</summary>
    public string? SortBy { get; set; }

    /// <summary>Sort direction. Defaults to ascending.</summary>
    public bool SortDescending { get; set; }
}
