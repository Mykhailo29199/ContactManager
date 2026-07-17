using ContactManager.Web.Data;
using ContactManager.Web.Repositories;
using ContactManager.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Data access - Dapper, no Entity Framework.
builder.Services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();
builder.Services.AddScoped<IContactRepository, ContactRepository>();

// Application services.
builder.Services.AddScoped<IContactService, ContactService>();
builder.Services.AddScoped<ICsvImportService, CsvImportService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Contacts/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Contacts}/{action=Index}/{id?}");

app.Run();
