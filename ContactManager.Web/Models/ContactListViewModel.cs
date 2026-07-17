namespace ContactManager.Web.Models;

public class ContactListViewModel
{
    public PagedResult<Contact> PagedContacts { get; set; } = new();
    public ContactQueryParameters Query { get; set; } = new();
}

/// <summary>
/// Lightweight DTO returned by the inline-edit AJAX endpoint. Keeping it separate
/// from Contact avoids over-posting issues (only the fields we accept are bound).
/// </summary>
public class ContactEditDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DateOfBirth { get; set; } = string.Empty; // parsed manually, see ContactsController
    public bool Married { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string Salary { get; set; } = string.Empty; // parsed manually to control the decimal format
}
