using ContactManager.Web.Models;

namespace ContactManager.Web.Services;

public interface ICsvImportService
{
    /// <summary>
    /// Parses the CSV, validates every row, saves the valid ones to the database and
    /// returns a summary. Never throws for bad data - only for I/O-level failures.
    /// </summary>
    Task<ImportResult> ImportAsync(Stream csvStream);
}
