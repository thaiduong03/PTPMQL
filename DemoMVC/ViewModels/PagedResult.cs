namespace DemoMVC.ViewModels;

public interface IPagedResult
{
    int PageNumber { get; }
    int PageSize { get; }
    int TotalCount { get; }
    int TotalPages { get; }
    int FirstItemNumber { get; }
    int LastItemNumber { get; }
    string? SearchTerm { get; }
}

public sealed class PagedResult<T> : IPagedResult
{
    public const int DefaultPageSize = 10;

    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int PageNumber { get; init; }
    public int PageSize { get; init; } = DefaultPageSize;
    public int TotalCount { get; init; }
    public string? SearchTerm { get; init; }

    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public int FirstItemNumber => TotalCount == 0 ? 0 : (PageNumber - 1) * PageSize + 1;
    public int LastItemNumber => Math.Min(PageNumber * PageSize, TotalCount);
}
