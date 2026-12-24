using LogBook.Client.Infrastructure;
using LogBook.Core.Auth;
using LogBook.Core.Data;
using LogBook.Core.Enums;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Site;

/// <summary>
/// The SystemLog viewer (Docs/Concepts/Logging.md): every entry in the SystemLog, newest first, for SuperAdmins only.
/// Read-only.
/// </summary>
[Authorize(Policy = Policies.SuperAdmin)]
public class LogModel : AdminPageModel
{
    private const int LogPageSize = 50;

    public LogModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    /// <summary>Free text: message, category or exception, or a member number.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    /// <summary>Only events with this code; null for all.</summary>
    [BindProperty(SupportsGet = true)]
    public LogStatusKoder? Code { get; set; }

    public Paged<SystemLog> Entries { get; private set; } = Paged<SystemLog>.Empty;

    public List<SelectListItem> CodeOptions { get; private set; } = [];

    public async Task OnGetAsync(int? p)
    {
        var query = Db.SystemLog.AsNoTracking();

        if (Code is { } code)
        {
            var eventName = code.ToString();
            query = query.Where(l => l.EventName == eventName);
        }

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim();
            var isNumber = long.TryParse(q, out var nr);
            query = query.Where(l =>
                l.Message.Contains(q)
                || l.Category.Contains(q)
                || (l.Exception != null && l.Exception.Contains(q))
                || (isNumber && l.MemberNumber == nr));
        }

        Entries = await query.OrderByDescending(l => l.SystemLogId).ToPagedAsync(NormalizePage(p), LogPageSize);
        CodeOptions = EnumText.Options<LogStatusKoder>(L).OrderBy(o => o.Text).ToList();
    }

    /// <summary>The localized name of a LogBook event; the class that logged it for everything else.</summary>
    public string EventText(SystemLog entry) =>
        Enum.TryParse<LogStatusKoder>(entry.EventName, out var code) && code.ToString() == entry.EventName
            ? EnumText.Name(L, code)
            : entry.Category[(entry.Category.LastIndexOf('.') + 1)..];

    /// <summary>The exception's type; the stack trace is in the table.</summary>
    public static string? ExceptionType(SystemLog entry) => entry.Exception?.Split('\n', 2)[0].Trim();
}
