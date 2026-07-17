using System.Globalization;
using ContactManager.Web.Models;
using ContactManager.Web.Repositories;
using CsvHelper;
using CsvHelper.Configuration;

namespace ContactManager.Web.Services;

/// <summary>
/// CsvHelper is used purely as a tokenizer here (it handles quoting, delimiters,
/// encoding, etc. far more robustly than a hand-rolled string.Split). Each row is
/// then validated field-by-field with ContactFieldParser so that one bad row is
/// reported and skipped instead of aborting the whole import.
/// </summary>
public class CsvImportService : ICsvImportService
{
    private readonly IContactRepository _repository;
    private readonly ILogger<CsvImportService> _logger;

    // Expected header names, matched case-insensitively and ignoring spaces/underscores.
    private static readonly Dictionary<string, string[]> ColumnAliases = new()
    {
        ["Name"] = new[] { "name" },
        ["DateOfBirth"] = new[] { "dateofbirth", "date of birth" },
        ["Married"] = new[] { "married" },
        ["Phone"] = new[] { "phone" },
        ["Salary"] = new[] { "salary" }
    };

    public CsvImportService(IContactRepository repository, ILogger<CsvImportService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<ImportResult> ImportAsync(Stream csvStream)
    {
        var result = new ImportResult();
        var validContacts = new List<Contact>();

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated = null,
            MissingFieldFound = null,
            BadDataFound = null,
            TrimOptions = TrimOptions.Trim
        };

        using var reader = new StreamReader(csvStream);
        using var csv = new CsvReader(reader, config);

        if (!await csv.ReadAsync() || !csv.ReadHeader())
        {
            result.RowErrors.Add("The file is empty or has no header row.");
            return result;
        }

        var headerMap = BuildHeaderMap(csv.HeaderRecord ?? Array.Empty<string>());
        var missingColumns = ColumnAliases.Keys.Where(c => !headerMap.ContainsKey(c)).ToList();
        if (missingColumns.Count > 0)
        {
            result.RowErrors.Add($"Missing required column(s): {string.Join(", ", missingColumns)}.");
            return result;
        }

        var rowNumber = 1; // header is row 1
        while (await csv.ReadAsync())
        {
            rowNumber++;
            result.TotalRows++;

            var rowErrors = new List<string>();

            string? Field(string logicalName) => csv.GetField(headerMap[logicalName]);

            ContactFieldParser.TryParseName(Field("Name"), out var name, out var nameError);
            if (nameError != null) rowErrors.Add(nameError);

            ContactFieldParser.TryParseDateOfBirth(Field("DateOfBirth"), out var dob, out var dobError);
            if (dobError != null) rowErrors.Add(dobError);

            ContactFieldParser.TryParseMarried(Field("Married"), out var married, out var marriedError);
            if (marriedError != null) rowErrors.Add(marriedError);

            ContactFieldParser.TryParsePhone(Field("Phone"), out var phone, out var phoneError);
            if (phoneError != null) rowErrors.Add(phoneError);

            ContactFieldParser.TryParseSalary(Field("Salary"), out var salary, out var salaryError);
            if (salaryError != null) rowErrors.Add(salaryError);

            if (rowErrors.Count > 0)
            {
                result.RowErrors.Add($"Row {rowNumber}: {string.Join(" ", rowErrors)}");
                continue;
            }

            validContacts.Add(new Contact
            {
                Name = name,
                DateOfBirth = dob,
                Married = married,
                Phone = phone,
                Salary = salary
            });
        }

        if (validContacts.Count > 0)
        {
            try
            {
                await _repository.InsertManyAsync(validContacts);
                result.SuccessCount = validContacts.Count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to bulk insert imported contacts");
                result.RowErrors.Add("Valid rows were parsed but could not be saved to the database. See server logs.");
            }
        }

        return result;
    }

    private static Dictionary<string, int> BuildHeaderMap(string[] header)
    {
        var normalisedHeader = header.Select(h => Normalise(h)).ToArray();
        var map = new Dictionary<string, int>();

        foreach (var (logicalName, aliases) in ColumnAliases)
        {
            for (var i = 0; i < normalisedHeader.Length; i++)
            {
                if (aliases.Any(alias => Normalise(alias) == normalisedHeader[i]))
                {
                    map[logicalName] = i;
                    break;
                }
            }
        }

        return map;
    }

    private static string Normalise(string value) =>
        value.Trim().ToLowerInvariant().Replace(" ", "").Replace("_", "");
}
