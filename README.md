# Contact Manager (Test Task)

ASP.NET Core MVC (.NET 8) app that imports contacts from a CSV file into MS SQL Server via
**Dapper** (no Entity Framework), and lets you filter, sort, paginate, inline-edit and delete
records from the browser.

## Stack

- ASP.NET Core MVC, .NET 8
- Dapper + `Microsoft.Data.SqlClient` for all data access
- CsvHelper for CSV tokenizing (quoting/encoding edge cases), with hand-written per-row
  validation so one bad row doesn't abort the whole file
- Vanilla JavaScript (`fetch`) on the client — no framework, to keep the "demonstrate the
  fundamentals" spirit of a trainee test task
- MS SQL Server (LocalDB by default)

## Project layout

```
ContactManager.Web/
  Controllers/ContactsController.cs      Index, List (AJAX), Upload, Edit, Delete
  Data/                                  IDbConnectionFactory + IContactRepository (Dapper)
  Services/                              ContactService, CsvImportService, field validation
  ViewComponents/ContactListViewComponent.cs
  Views/
    Shared/_Header.cshtml, _Footer.cshtml   <- required partials
    Shared/Components/ContactList/Default.cshtml <- required view component
    Contacts/Index.cshtml
  Database/                              *.sql — schema lives here, not in migrations
  wwwroot/js/contacts.js                 filter/sort/page/inline-edit/delete logic
sample-contacts.csv                      a file to try the upload with (includes 2
                                          intentionally invalid rows to show validation)
```

## Setup

1. **Create the database.** Run the scripts in `ContactManager.Web/Database/` in order
   against your SQL Server / LocalDB instance (e.g. via `sqlcmd` or SSMS):
   - `01_CreateDatabase.sql`
   - `02_CreateContactsTable.sql`
   - `03_SampleData.sql` (optional — a handful of rows so the grid isn't empty on first run)

2. **Check the connection string** in `ContactManager.Web/appsettings.json`. The default
   targets LocalDB:
   ```
   Server=(localdb)\MSSQLLocalDB;Database=ContactManager;Trusted_Connection=True;TrustServerCertificate=True
   ```
   Point it at a full SQL Server instance instead if you don't have LocalDB installed.

3. **Restore & run:**
   ```bash
   cd ContactManager.Web
   dotnet restore
   dotnet run
   ```
   Then open the URL printed in the console (e.g. `https://localhost:5001`).

4. Try uploading `sample-contacts.csv` from the repo root — it has 3 valid rows and 2
   invalid ones, so you can see both the success count and the per-row error messages.

## How the requirements map to the code

| Requirement | Where |
|---|---|
| Upload CSV, parse, save to MS SQL | `ContactsController.Upload` → `CsvImportService` → `ContactRepository.InsertManyAsync` |
| Filter/sort by any column via JS | `wwwroot/js/contacts.js` listens for header clicks / search input and calls `Contacts/List` over `fetch`, swapping the table's HTML without a full page reload |
| Inline edit + delete | Edit turns a row's cells into inputs client-side; Save posts JSON to `Contacts/Edit`; Delete posts to `Contacts/Delete`. Both are handled without leaving the page |
| Validation & error handling | `ContactFieldParser` centralises field-level rules, reused by both the CSV importer and inline edit, so the same row that fails validation on upload also fails on edit. Controllers return structured JSON errors (`400`) instead of throwing |
| Server-side pagination & ordering | `ContactQueryParameters` whitelists sortable columns; `ContactRepository.GetPagedAsync` builds the `ORDER BY` / `OFFSET-FETCH` query and does the real work — the client never sorts/pages data it wasn't given |
| ViewComponent + partials | `ContactListViewComponent` renders the table; `Index.cshtml` invokes it on first load, `ContactsController.List` returns the exact same view as a partial for AJAX refreshes. `_Header.cshtml` / `_Footer.cshtml` are separate partials rendered from `_Layout.cshtml` |
| Dapper, not EF, SQL in its own folder | `Data/ContactRepository.cs`; raw schema scripts live in `Database/*.sql` (no EF migrations anywhere) |

### A note on "filter/sort via JavaScript" vs. "pagination/ordering server-side"

Both requirements are satisfied by the same mechanism rather than two separate code paths:
the client-side script owns *triggering* the request (header click, typing in the search
box, changing page) and swapping the DOM, but the actual sorting/filtering/paging math is
always done in SQL (`ORDER BY`, `LIKE`, `OFFSET/FETCH`) — there is no data sitting in the
browser to sort behind the server's back. This avoids the two requirements contradicting
each other (client-side-only sort can't be correct once data is paginated server-side).

## What's intentionally out of scope (8-hour budget)

- Automated tests (would add xUnit + a repository test against LocalDB/SQLite given more
  time)
- AuthN/AuthZ — single-user, local tool as scoped
- CSV export / bulk delete
- A dedicated `ContactExists` check before insert (duplicates are currently allowed, since
  the task doesn't define what makes two contacts "the same")

## Committing to git

```bash
cd ContactManager
git init
git add .
git commit -m "Contact Manager test task: CSV import, Dapper, inline edit, paging/sorting"
git branch -M main
git remote add origin <your-repo-url>
git push -u origin main
```
