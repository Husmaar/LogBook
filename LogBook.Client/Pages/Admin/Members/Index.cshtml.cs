using LogBook.Client.Infrastructure;
using LogBook.Core.Data;
using LogBook.Core.Enums;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Members;

public class IndexModel : AdminPageModel
{
    public IndexModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    /// <summary>Statuses to show; active members only when none is chosen.</summary>
    [BindProperty(SupportsGet = true)]
    public List<MedlemsStatus> Status { get; set; } = [];

    public Paged<Rowers> Members { get; private set; } = Paged<Rowers>.Empty;

    public async Task OnGetAsync(int? p)
    {
        Status = StatusFilter.Selected(Status, MedlemsStatus.Medlem);
        var query = Db.Rowers.AsNoTracking().Where(m => Status.Contains(m.MemberStatus));

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim();
            var isNumber = long.TryParse(q, out var nr);
            query = query.Where(m =>
                m.FirstName.Contains(q)
                || m.LastName.Contains(q)
                || (m.Email != null && m.Email.Contains(q))
                || (isNumber && m.MemberNumber == nr));
        }

        Members = await query.OrderBy(m => m.MemberNumber).ToPagedAsync(NormalizePage(p), PageSize);
    }

    /// <summary>Index?handler=Details&amp;id=…: the content of the details modal (fetched by Modal.ts).</summary>
    public async Task<IActionResult> OnGetDetailsAsync(long id)
    {
        var item = await Db.Rowers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNumber == id);
        if (item is null) return NotFound();
        var tripCount = await Db.TripParticipants.CountAsync(t => t.MemberNumber == id);
        var boatCount = await Db.Boats.CountAsync(b => b.OwnerMemberNumber == id);
        return Partial("_DetailsDialog", new MemberDetails(item, MemberRules.DisplayName(item), tripCount, boatCount));
    }
}

/// <summary>Model of _DetailsDialog.cshtml.</summary>
public sealed record MemberDetails(Rowers Item, string DisplayName, int TripCount, int BoatCount);
