using System.Globalization;

namespace ContactManager.Web.Services;

/// <summary>
/// Centralises the "loose" parsing rules for the CSV/inline-edit fields so the
/// same rules apply whether a value came from an uploaded file or a browser edit.
/// </summary>
public static class ContactFieldParser
{
    private static readonly string[] DateFormats =
    {
        "yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy", "d/M/yyyy", "yyyy/MM/dd"
    };

    public static bool TryParseName(string? raw, out string name, out string? error)
    {
        name = (raw ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            error = "Name is required.";
            return false;
        }
        if (name.Length > 200)
        {
            error = "Name must be 200 characters or fewer.";
            return false;
        }
        error = null;
        return true;
    }

    public static bool TryParseDateOfBirth(string? raw, out DateTime dateOfBirth, out string? error)
    {
        dateOfBirth = default;
        var value = (raw ?? string.Empty).Trim();

        if (!DateTime.TryParseExact(value, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out dateOfBirth)
            && !DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out dateOfBirth))
        {
            error = $"'{value}' is not a recognised date. Use yyyy-MM-dd.";
            return false;
        }

        if (dateOfBirth > DateTime.Today)
        {
            error = "Date of birth cannot be in the future.";
            return false;
        }
        if (dateOfBirth < new DateTime(1900, 1, 1))
        {
            error = "Date of birth must be after 1900-01-01.";
            return false;
        }

        error = null;
        return true;
    }

    public static bool TryParseMarried(string? raw, out bool married, out string? error)
    {
        var value = (raw ?? string.Empty).Trim().ToLowerInvariant();
        switch (value)
        {
            case "true":
            case "yes":
            case "y":
            case "1":
                married = true;
                error = null;
                return true;
            case "false":
            case "no":
            case "n":
            case "0":
            case "":
                married = false;
                error = null;
                return true;
            default:
                married = false;
                error = $"'{raw}' is not a recognised boolean value (expected true/false, yes/no).";
                return false;
        }
    }

    public static bool TryParsePhone(string? raw, out string phone, out string? error)
    {
        phone = (raw ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(phone))
        {
            error = "Phone is required.";
            return false;
        }
        if (phone.Length > 30)
        {
            error = "Phone must be 30 characters or fewer.";
            return false;
        }
        error = null;
        return true;
    }

    public static bool TryParseSalary(string? raw, out decimal salary, out string? error)
    {
        var value = (raw ?? string.Empty).Trim();
        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out salary))
        {
            error = $"'{value}' is not a valid decimal salary.";
            return false;
        }
        if (salary < 0)
        {
            error = "Salary cannot be negative.";
            return false;
        }
        error = null;
        return true;
    }
}
