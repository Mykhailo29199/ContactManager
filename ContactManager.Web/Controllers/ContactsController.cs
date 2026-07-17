using ContactManager.Web.Models;
using ContactManager.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ContactManager.Web.Controllers;

public class ContactsController : Controller
{
    private readonly IContactService _contactService;
    private readonly ICsvImportService _csvImportService;
    private readonly ILogger<ContactsController> _logger;
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    public ContactsController(
        IContactService contactService,
        ICsvImportService csvImportService,
        ILogger<ContactsController> logger)
    {
        _contactService = contactService;
        _csvImportService = csvImportService;
        _logger = logger;
    }

    // GET /Contacts  (Contacts/Index is also configured as the app's default route)
    [HttpGet]
    public IActionResult Index([FromQuery] ContactQueryParameters query)
    {
        // The ViewComponent does the actual data fetch; the view just needs the
        // query to pass along so the initial render and later AJAX calls agree.
        ViewBag.Query = query;
        return View();
    }

    // GET /Contacts/List  -> partial re-render used by the client script for
    // paging / sorting / searching, without a full page reload.
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ContactQueryParameters query)
    {
        var paged = await _contactService.GetContactsAsync(query);
        var model = new ContactListViewModel { PagedContacts = paged, Query = query };
        return PartialView("~/Views/Shared/Components/ContactList/Default.cshtml", model);
    }

    // POST /Contacts/Upload  -> CSV upload
    [HttpPost]
    [RequestSizeLimit(MaxFileSizeBytes)]
    public async Task<IActionResult> Upload(IFormFile? file)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "Please choose a CSV file to upload." });
        }

        if (!Path.GetExtension(file.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Only .csv files are accepted." });
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return BadRequest(new { message = "File is too large. Maximum size is 5 MB." });
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await _csvImportService.ImportAsync(stream);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CSV import failed for file {FileName}", file.FileName);
            return StatusCode(500, new { message = "An unexpected error occurred while importing the file." });
        }
    }

    // POST /Contacts/Edit  -> inline edit (AJAX, one row at a time)
    [HttpPost]
    public async Task<IActionResult> Edit([FromBody] ContactEditDto dto)
    {
        if (dto is null)
        {
            return BadRequest(new { message = "No data received." });
        }

        var (success, error) = await _contactService.UpdateContactAsync(dto);
        if (!success)
        {
            return BadRequest(new { message = error });
        }

        var updated = await _contactService.GetByIdAsync(dto.Id);
        return Ok(updated);
    }

    // POST /Contacts/Delete  -> delete a single row (AJAX)
    [HttpPost]
    public async Task<IActionResult> Delete([FromForm] int id)
    {
        var success = await _contactService.DeleteContactAsync(id);
        if (!success)
        {
            return BadRequest(new { message = "Contact not found or could not be deleted." });
        }

        return Ok(new { message = "Deleted." });
    }

    [HttpGet]
    [Route("/Contacts/Error")]
    public IActionResult Error() => Problem(title: "An unexpected error occurred.");
}
