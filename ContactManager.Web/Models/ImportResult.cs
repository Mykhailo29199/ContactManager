namespace ContactManager.Web.Models;

public class ImportResult
{
    public int TotalRows { get; set; }
    public int SuccessCount { get; set; }
    public int ErrorCount => RowErrors.Count;
    public List<string> RowErrors { get; set; } = new();
}
