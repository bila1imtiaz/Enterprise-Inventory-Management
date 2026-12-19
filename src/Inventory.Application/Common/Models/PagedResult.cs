namespace Inventory.Application.Common.Models;

/// <summary>
/// Wrapper for paged lists so the Angular tables know how many pages there are.
/// </summary>
public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; }
    public int TotalCount { get; }
    public int Page { get; }
    public int PageSize { get; }

    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;

    public PagedResult(IReadOnlyList<T> items, int totalCount, int page, int pageSize)
    {
        Items = items;
        TotalCount = totalCount;
        Page = page;
        PageSize = pageSize;
    }

    // handy for turning PagedResult<Product> into PagedResult<ProductDto> without redoing the counts
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> mapper)
        => new(Items.Select(mapper).ToList(), TotalCount, Page, PageSize);
}

/// <summary>
/// Common paging params. OOP - Inheritance: ProductQueryParams and OrderQueryParams extend this.
/// </summary>
public abstract class PagingParams
{
    private const int MaxPageSize = 100;
    private int _pageSize = 20;
    private int _page = 1;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    // Encapsulation: clamp the page size so nobody asks for 1 million rows
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? 20 : Math.Min(value, MaxPageSize);
    }

    public string? Search { get; set; }
}
