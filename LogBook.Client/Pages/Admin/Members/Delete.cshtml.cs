using LogBook.Core.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Members;

public class DeleteModel : AdminPageModel
{
    public DeleteModel(LogBookContext db, IStringLocalizer<SharedResource> localizer) : base(db, localizer)
    {
    }

    public Rowers Item { get; private set; } = null!;

    public string DisplayName => MemberRules.DisplayName(Item);

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var item = await Db.Rowers.AsNoTracking().FirstOrDefaultAsync(m => m.MemberNumber == id);
        if (item is null) return NotFound();
        Item = item;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long id)
    {
        var item = await Db.Rowers.FirstOrDefaultAsync(m => m.MemberNumber == id);
        if (item is null) return NotFound();
        Item = item;

        Db.Rowers.Remove(item);
        try
        {
            await Db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            Db.Entry(item).State = EntityState.Unchanged;
            ModelState.AddModelError(string.Empty, L["MemberDeleteBlocked"]);
            return Page();
        }

        return RedirectToPage("Index");
    }
}
