namespace ContactManager.Web.Models;

/// <summary>
/// Everything the repository needs to build the SQL query: which page, how it is
/// sorted, and an optional free-text search that is matched against Name/Phone.
/// Bound directly from the query string on GET requests.
/// </summary>
public class ContactQueryParameters
{
    private static readonly HashSet<string> AllowedSortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        "Name", "DateOfBirth", "Married", "Phone", "Salary"
    };

    private int _page = 1;
    private int _pageSize = 10;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value is < 1 or > 200 ? 10 : value;
    }

    public string? Search { get; set; }

    private string _sortColumn = "Name";
    public string SortColumn
    {
        get => _sortColumn;
        set => _sortColumn = AllowedSortColumns.Contains(value ?? string.Empty) ? value! : "Name";
    }

    private string _sortDirection = "ASC";
    public string SortDirection
    {
        get => _sortDirection;
        set => _sortDirection = string.Equals(value, "DESC", StringComparison.OrdinalIgnoreCase) ? "DESC" : "ASC";
    }
}
