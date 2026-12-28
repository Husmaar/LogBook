using System.Globalization;

using LogBook.Client;
using LogBook.Client.Infrastructure;
using LogBook.Core.Auth;
using LogBook.Core.Auth.Local;
using LogBook.Core.Data;
using LogBook.Core.Import;
using LogBook.Core.Logging;
using LogBook.Core.Services;
using LogBook.Core.Services.Interfaces;
using LogBook.Core.Statistics;
using LogBook.Socket;

using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

var builder = WebApplication.CreateBuilder(args);

// ILogger also writes to the SystemLog table (Docs/Concepts/Logging.md). First, so its writer is stopped last.
builder.Services.AddSystemLog();

builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

// Localization: all user-facing texts live in Resources/SharedResource.*.resx.
// The UI culture (texts, display formatting via Infrastructure.Fmt) is a site-wide setting, Localization:UICulture
// ("da-DK" or "en-US"); it does not follow the browser, a cookie or the query string. The *formatting* culture used
// by model binding stays invariant, because HTML5 inputs always post ISO dates and "."-decimals regardless of language.
var supportedUICultures = new[] { new CultureInfo("da-DK"), new CultureInfo("en-US") };
var uiCultureName = builder.Configuration["Localization:UICulture"] ?? "da-DK";
var uiCulture = supportedUICultures.FirstOrDefault(c => c.Name.Equals(uiCultureName.Trim(), StringComparison.OrdinalIgnoreCase))
    ?? throw new InvalidOperationException(
        $"Unsupported Localization:UICulture '{uiCultureName}'. Supported values are 'da-DK' and 'en-US'.");

// Features:Admin:Menu:Members hides "Medlemmer" in the admin menu (Pages/Shared/_AdminLayout.cshtml).
builder.Services.Configure<FeaturesOptions>(builder.Configuration.GetSection(FeaturesOptions.SectionName));

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture, uiCulture);
    options.SupportedCultures = new[] { CultureInfo.InvariantCulture };
    options.SupportedUICultures = new[] { uiCulture };
    options.RequestCultureProviders.Clear();
});

builder.Services.AddRazorPages(options =>
    {
        // The log book client lives at /Client; the old /Logbog/Klient URL stays valid for existing links.
        // The route added last is the one asp-page links use.
        options.Conventions.AddPageRoute("/Logbook/Client", "Logbog/Klient/{id?}");
        options.Conventions.AddPageRoute("/Logbook/Client", "Client/{id?}");
        // AccessDenied moved to Pages/Account; the old URLs keep working.
        options.Conventions.AddPageRoute("/Account/AccessDenied", "Logbog/AccessDenied");
        options.Conventions.AddPageRoute("/Account/AccessDenied", "Logbook/AccessDenied");

        // Every admin page lives in Pages/Admin, so all admin URLs start with /Admin, and the whole folder requires an
        // admin role (Docs/Concepts/Authorization.md, section 4.2). AdminPageModel carries the same policy as belt-and-braces.
        options.Conventions.AuthorizeFolder("/Admin", Policies.AdminArea);
    })
    .AddViewLocalization()
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));

// Model binding error texts (e.g. "The value '' is invalid.") come from the shared resources too.
builder.Services.AddOptions<MvcOptions>()
    .Configure<IStringLocalizer<SharedResource>>((options, localizer) =>
    {
        // The admin forms bind entities. Without this, MVC demands their non-nullable navigation properties (Boats.Rowers,
        // BoatDifficulties.BoatTypes), which no form posts, and rejects every save. The *Rules classes check what is required.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

        var messages = options.ModelBindingMessageProvider;
        messages.SetAttemptedValueIsInvalidAccessor((value, field) => localizer["Binding_AttemptedValueIsInvalid", value, field]);
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => localizer["Binding_ValueIsInvalid", value]);
        messages.SetValueIsInvalidAccessor(value => localizer["Binding_ValueIsInvalid", value]);
        messages.SetUnknownValueIsInvalidAccessor(field => localizer["Binding_UnknownValueIsInvalid", field]);
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => localizer["Binding_NonPropertyUnknownValueIsInvalid"]);
        messages.SetValueMustBeANumberAccessor(field => localizer["Binding_ValueMustBeANumber", field]);
        messages.SetNonPropertyValueMustBeANumberAccessor(() => localizer["Binding_NonPropertyValueMustBeANumber"]);
        messages.SetValueMustNotBeNullAccessor(value => localizer["Binding_ValueMustNotBeNull", value]);
        messages.SetMissingBindRequiredValueAccessor(field => localizer["Binding_MissingBindRequiredValue", field]);
        messages.SetMissingKeyOrValueAccessor(() => localizer["Binding_MissingKeyOrValue"]);
        messages.SetMissingRequestBodyRequiredValueAccessor(() => localizer["Binding_MissingRequestBodyRequiredValue"]);
    });

// The API controllers in LogBook.API are served from this host: the kiosk client's under /api/<resource>
// (Controllers/Client) and the statistics API for the club's website under /api/statistics (Controllers/Statistics).
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null);

builder.Services.AddMemoryCache();

const string connectionStringName = "LogBook";
var connectionString = builder.Configuration.GetConnectionString(connectionStringName)
    ?? throw new InvalidOperationException($"Connection string '{connectionStringName}' was not found.");
var databaseProvider = builder.Configuration["Database:Provider"]
    ?? throw new InvalidOperationException("Database provider setting 'Database:Provider' was not found.");

builder.Services.AddDbContext<LogBookContext>(options =>
{
    switch (databaseProvider.Trim().ToLowerInvariant())
    {
        case "sqlserver":
            options.UseSqlServer(connectionString);
            break;
        case "mysql":
            options.UseMySQL(connectionString);
            break;
        default:
            throw new InvalidOperationException(
                $"Unsupported database provider '{databaseProvider}'. Supported values are 'SqlServer' and 'MySql'.");
    }
});

// Outgoing mail (password reset, damaged boats) through the SMTP server in Mail:Smtp; off until it is filled in.
builder.Services.Configure<MailOptions>(builder.Configuration.GetSection(MailOptions.SectionName));
builder.Services.PostConfigure<MailOptions>(options =>
{
    if (!string.IsNullOrWhiteSpace(options.Smtp.PickupDirectory))
        options.Smtp.PickupDirectory = Path.Combine(builder.Environment.ContentRootPath, options.Smtp.PickupDirectory);
});
builder.Services.AddSingleton<IMailService, SmtpMailService>();
builder.Services.AddSingleton<IBoatDamageNotifier, BoatDamageMail>();
builder.Services.AddScoped<ILogbookService, LogbookService>();

// Member import from the club's member system (Docs/Import_architecture.md). The active source is Import:Source.
builder.Services.AddMemberImport(builder.Configuration);
builder.Services.AddSingleton<LogbookWebSockets>();

// Statistics for the club's website (Docs/StatisticsApi.md), guarded by the API keys in StatisticsApi:ApiKeys.
builder.Services.AddStatisticsApi(builder.Configuration);

// Admin authentication and authorization (Docs/Concepts/Authorization.md). The active identity provider is Auth:Provider.
builder.Services.AddLogBookAuth(builder.Configuration);

var app = builder.Build();

// "dotnet run --project LogBook -- --set-password 985814" sets a member's password from the console and exits.
if (SetPasswordCommand.TryParse(args, out var setPasswordFor))
{
    return await SetPasswordCommand.RunAsync(app.Services, setPasswordFor, ReadPasswordFromConsole, Console.Out);
}

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseRequestLocalization();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();

// The log book client used to be the site root; existing kiosks and bookmarks are sent on to it.
app.MapGet("/", () => Results.LocalRedirect("~/Client"));

app.MapLogbookWebSockets();

app.Run();
return 0;

static string? ReadPasswordFromConsole()
{
    if (Console.IsInputRedirected) return Console.ReadLine();

    var password = new System.Text.StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter) return password.ToString();
        if (key.Key == ConsoleKey.Backspace)
        {
            if (password.Length > 0) password.Length--;
        }
        else if (!char.IsControl(key.KeyChar))
        {
            password.Append(key.KeyChar);
        }
    }
}

/// <summary>Makes the entry point visible to WebApplicationFactory in LogBook.Tests.</summary>
public partial class Program
{
}
