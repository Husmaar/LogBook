using System.Globalization;

using LogBook.Client.Infrastructure;
using LogBook.Core.Auth;
using LogBook.Core.Data;
using LogBook.Core.Enums;
using LogBook.Core.Import;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Members;

/// <summary>
/// Member import in two steps (Docs/Import_architecture.md, section 11). Preview fetches from the configured
/// source and shows the plan, which is kept in the memory cache under a token for a quarter of an hour;
/// Apply writes the changes the administrator left ticked.
/// </summary>
public class ImportModel : AdminPageModel
{
    private const string CacheKeyPrefix = "MemberImportPlan:";
    private static readonly TimeSpan PreviewLifetime = TimeSpan.FromMinutes(15);

    private readonly IMemberImportService _import;
    private readonly IMemberImportSource _source;
    private readonly IMemoryCache _cache;
    private readonly ILogger<ImportModel> _logger;

    public ImportModel(
        LogBookContext db,
        IStringLocalizer<SharedResource> localizer,
        IMemberImportService import,
        IMemberImportSource source,
        IMemoryCache cache,
        ILogger<ImportModel> logger) : base(db, localizer)
    {
        _import = import;
        _source = source;
        _cache = cache;
        _logger = logger;
    }

    public string SourceName => _source.Name;
    public bool IsConfigured => _source is not NoMemberImportSource;
    public bool NeedsUpload => _source.Capabilities.HasFlag(ImportSourceCapabilities.NeedsUpload);

    /// <summary>The SystemLog row of the last finished import, if any.</summary>
    public SystemLog? LastImport { get; private set; }

    public ImportPlan? Plan { get; private set; }
    public ImportResult? Result { get; private set; }
    public string? Error { get; private set; }

    [BindProperty]
    public string? Token { get; set; }

    /// <summary>Keys of the changes left ticked in the preview.</summary>
    [BindProperty]
    public string[] Include { get; set; } = [];

    [BindProperty]
    public IFormFile? Upload { get; set; }

    public async Task OnGetAsync() => await LoadLastImportAsync();

    public async Task<IActionResult> OnPostPreviewAsync(CancellationToken cancellationToken)
    {
        await LoadLastImportAsync();

        if (!IsConfigured)
        {
            Error = L["ImportNotConfigured"];
            return Page();
        }
        if (NeedsUpload && Upload is null)
        {
            Error = L["ImportChooseFile"];
            return Page();
        }

        try
        {
            await using var stream = Upload?.OpenReadStream();
            var plan = await _import.PreviewAsync(new ImportRequest(stream, Upload?.FileName), cancellationToken);

            Token = Guid.NewGuid().ToString("N");
            _cache.Set(CacheKeyPrefix + Token, plan, PreviewLifetime);
            Plan = plan;
        }
        catch (ImportSourceException ex)
        {
            _logger.LogWarning(ex, "Fetching members from {Source} failed", SourceName);
            Error = L["ImportFetchFailed", SourceName, ex.Message];
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Member import preview from {Source} failed", SourceName);
            Error = L["ImportFetchFailed", SourceName, ex.GetBaseException().Message];
        }

        return Page();
    }

    public async Task<IActionResult> OnPostApplyAsync(CancellationToken cancellationToken)
    {
        await LoadLastImportAsync();

        if (string.IsNullOrEmpty(Token) || !_cache.TryGetValue(CacheKeyPrefix + Token, out ImportPlan? plan) || plan is null)
        {
            Error = L["ImportExpired"];
            return Page();
        }

        var included = new HashSet<string>(Include, StringComparer.Ordinal);
        var excluded = plan.Changes
            .Where(c => ImportPlan.IsWrite(c.Kind) && !included.Contains(c.Key))
            .Select(c => c.Key)
            .ToHashSet(StringComparer.Ordinal);

        var result = await _import.ApplyAsync(plan, new ImportApplyOptions(excluded, AdminPrincipal.MemberNumber(User)), cancellationToken);
        if (result.Busy)
        {
            Error = L["ImportRunning"];
            Plan = plan;
            return Page();
        }

        _cache.Remove(CacheKeyPrefix + Token);
        Result = result;
        await LoadLastImportAsync();
        return Page();
    }

    private async Task LoadLastImportAsync() =>
        LastImport = await Db.SystemLog.AsNoTracking()
            .Where(l => l.EventName == nameof(LogStatusKoder.MedlemsImportAfsluttet))
            .OrderByDescending(l => l.SystemLogId)
            .FirstOrDefaultAsync();

    // Display helpers -------------------------------------------------------------------------------

    public string KindLabel(ImportChangeKind kind) => kind switch
    {
        ImportChangeKind.Create => L["ImportNew"],
        ImportChangeKind.Update => L["ImportChanged"],
        ImportChangeKind.Resign => L["ImportResigned"],
        ImportChangeKind.Skipped => L["ImportSkipped"],
        _ => L["ImportUnchanged"],
    };

    /// <summary>Names, source and external id are already visible on a Create row; only the other fields are listed.</summary>
    public static bool ShowOnCreate(string field) =>
        field is not (nameof(Rowers.FirstName) or nameof(Rowers.LastName) or nameof(Rowers.ExternalSource) or nameof(Rowers.ExternalId));

    public string FieldLabel(string field) => field switch
    {
        nameof(Rowers.FirstName) => L["FirstName"],
        nameof(Rowers.LastName) => L["LastName"],
        nameof(Rowers.Email) => L["Mail"],
        nameof(Rowers.BirthDate) => L["Birthday"],
        nameof(Rowers.MemberStatus) => L["Status"],
        nameof(Rowers.EppLicenseNumber) => L["EppLicenseNumber"],
        nameof(Rowers.ExternalSource) => L["ExternalSource"],
        nameof(Rowers.ExternalId) => L["ExternalId"],
        _ => field,
    };

    /// <summary>Formats a before/after value from the plan (dates are yyyy-MM-dd, statuses enum names) for display.</summary>
    public string ValueText(string field, string? value)
    {
        if (string.IsNullOrEmpty(value)) return Fmt.Dash;
        if (field == nameof(Rowers.MemberStatus) && Enum.TryParse<MedlemsStatus>(value, out var status))
            return EnumText.Name(L, status);
        if (field == nameof(Rowers.BirthDate)
            && DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return Fmt.Date(date);
        return value;
    }

    /// <summary>Reason codes (comma-separated) become localised texts; unknown codes are shown as-is.</summary>
    public string ReasonText(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return Fmt.Dash;
        var texts = reason.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(code =>
            {
                var text = L["ImportReason_" + code];
                return text.ResourceNotFound ? code : text.Value;
            });
        return string.Join(", ", texts);
    }
}
