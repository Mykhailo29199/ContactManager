using ContactManager.Web.Models;
using ContactManager.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContactManager.Web.ViewComponents;

/// <summary>
/// Encapsulates the "list of contacts" widget as required by the task. The Index
/// view invokes it for the initial render; the ContactsController's List action
/// invokes the same view (via PartialView) to refresh it over AJAX after a
/// page/sort/search change, an inline edit, or a delete.
/// </summary>
public class ContactListViewComponent : ViewComponent
{
    private readonly IContactService _contactService;

    public ContactListViewComponent(IContactService contactService)
    {
        _contactService = contactService;
    }

    public async Task<IViewComponentResult> InvokeAsync(ContactQueryParameters query)
    {
        var paged = await _contactService.GetContactsAsync(query);

        var model = new ContactListViewModel
        {
            PagedContacts = paged,
            Query = query
        };

        return View(model);
    }
}
