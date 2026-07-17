using ContactManager.Web.Models;

namespace ContactManager.Web.Repositories;

public interface IContactRepository
{
    Task<(IEnumerable<Contact> Items, int TotalCount)> GetPagedAsync(ContactQueryParameters query);
    Task<Contact?> GetByIdAsync(int id);
    Task<int> InsertAsync(Contact contact);
    Task InsertManyAsync(IEnumerable<Contact> contacts);
    Task<bool> UpdateAsync(Contact contact);
    Task<bool> DeleteAsync(int id);
}
