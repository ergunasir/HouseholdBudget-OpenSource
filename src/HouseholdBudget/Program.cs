using System.Globalization;
using HouseholdBudget.Application;
using HouseholdBudget.Components;
using HouseholdBudget.Infrastructure.Persistence;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var databaseDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
var connectionString = builder.Configuration.GetConnectionString("Household");
if (connectionString is null)
{
    Directory.CreateDirectory(databaseDirectory);
    connectionString = $"Data Source={Path.Combine(databaseDirectory, "householdbudget.db")}";
}

builder.Services.AddDbContext<HouseholdDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddScoped<FinanceService>();
builder.Services.AddLocalization();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

var supportedCultures = new[] { new CultureInfo("en"), new CultureInfo("tr") };
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("en");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    options.RequestCultureProviders =
    [
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider(),
    ];
});

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<HouseholdDbContext>();
    await database.Database.EnsureCreatedAsync();
}

app.UseRequestLocalization();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAntiforgery();
app.MapPost("/culture", async (HttpContext context) =>
{
    var form = await context.Request.ReadFormAsync();
    var culture = form["culture"].ToString();
    var returnUrl = form["returnUrl"].ToString();
    var selected = supportedCultures.FirstOrDefault(item => item.Name.Equals(culture, StringComparison.OrdinalIgnoreCase));
    if (selected is null)
    {
        return Results.BadRequest();
    }

    context.Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(selected)),
        new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, SameSite = SameSiteMode.Lax });
    return Results.LocalRedirect(string.IsNullOrWhiteSpace(returnUrl) || !returnUrl.StartsWith('/') || returnUrl.StartsWith("//", StringComparison.Ordinal)
        ? "/"
        : returnUrl);
});
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();

public partial class Program
{
}
