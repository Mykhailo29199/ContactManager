using ContactManager.Web.Models;

namespace ContactManager.Web.Services;

public interface IContactService
{
    Task<PagedResult<Contact>> GetContactsAsync(ContactQueryParameters query);
    Task<Contact?> GetByIdAsync(int id);
    Task<(bool Success, string? Error)> UpdateContactAsync(ContactEditDto dto);
    Task<bool> DeleteContactAsync(int id);
}
