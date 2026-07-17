using ContactManager.Web.Models;
using ContactManager.Web.Repositories;

namespace ContactManager.Web.Services;

public class ContactService : IContactService
{
    private readonly IContactRepository _repository;
    private readonly ILogger<ContactService> _logger;

    public ContactService(IContactRepository repository, ILogger<ContactService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<PagedResult<Contact>> GetContactsAsync(ContactQueryParameters query)
    {
        var (items, totalCount) = await _repository.GetPagedAsync(query);
        return new PagedResult<Contact>
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    public Task<Contact?> GetByIdAsync(int id) => _repository.GetByIdAsync(id);

    public async Task<(bool Success, string? Error)> UpdateContactAsync(ContactEditDto dto)
    {
        if (!ContactFieldParser.TryParseName(dto.Name, out var name, out var nameError))
            return (false, nameError);
        if (!ContactFieldParser.TryParseDateOfBirth(dto.DateOfBirth, out var dob, out var dobError))
            return (false, dobError);
        if (!ContactFieldParser.TryParsePhone(dto.Phone, out var phone, out var phoneError))
            return (false, phoneError);
        if (!ContactFieldParser.TryParseSalary(dto.Salary, out var salary, out var salaryError))
            return (false, salaryError);

        var contact = new Contact
        {
            Id = dto.Id,
            Name = name,
            DateOfBirth = dob,
            Married = dto.Married,
            Phone = phone,
            Salary = salary
        };

        try
        {
            var updated = await _repository.UpdateAsync(contact);
            return updated ? (true, null) : (false, "Contact not found.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update contact {ContactId}", dto.Id);
            return (false, "Unexpected error while saving. Please try again.");
        }
    }

    public async Task<bool> DeleteContactAsync(int id)
    {
        try
        {
            return await _repository.DeleteAsync(id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete contact {ContactId}", id);
            return false;
        }
    }
}
