namespace AutoCare.Common.Responses;

// Type overview:
// Generic paging contract containing one page of items and the metadata required to render pagination controls.
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new List<T>();

    // One-based index of the current result page.
    public int PageNumber { get; set; }

    // Maximum number of records requested for one page.
    public int PageSize { get; set; }

    // Total matching records across all pages.
    public int TotalCount { get; set; }

    // Calculated number of result pages derived from TotalCount and PageSize.
    public int TotalPages =>
        (int)Math.Ceiling((double)TotalCount / PageSize);
}
