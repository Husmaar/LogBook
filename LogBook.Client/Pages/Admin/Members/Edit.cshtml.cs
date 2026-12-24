using LogBook.Core.Auth;
using LogBook.Core.Auth.Local;
using LogBook.Core.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace LogBook.Client.Pages.Admin.Members;

public class EditModel : AdminPageModel
{
    private readonly IPasswordHasher<Rowers> _hasher;
    private readonly IOptions<AuthOptions> _auth;

    public EditModel(LogBookContext db, IStringLocalizer<SharedResource> localizer, IPasswordHasher<Rowers> hasher, IOptions<AuthOptions> auth)
        : base(db, localizer)
    {
        _hasher = hasher;
        _auth = auth;
    }

    public Rowers Item { get; private set; } = null!;

    /// <summary>Sets a new Local-provider password (hashed; Docs/Concepts/Authorization.md, section 5.1, step 6). Empty keeps the current one.</summary>
    [BindProperty]
    public string? NewPassword { get; set; }

    /// <summary>Removes the password so the member can no longer log in with the Local provider.</summary>
    [BindProperty]
    public bool ClearPassword { get; set; }

    public string DisplayName => MemberRules.DisplayName(Item);

    public bool HasPassword => Item.PasswordHash is not null;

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

        await TryUpdateModelAsync(item, MemberRules.Prefix, MemberRules.Bindable);
        MemberRules.Validate(item, this);
        if (!ClearPassword) MemberRules.ValidatePassword(NewPassword, item, _auth.Value.ClubName, this, nameof(NewPassword));

        Item = item;
        if (!ModelState.IsValid) return Page();

        if (ClearPassword)
            MemberPasswords.Clear(item, DateTime.Now);
        else if (!string.IsNullOrWhiteSpace(NewPassword))
            MemberPasswords.Set(item, _hasher, NewPassword, DateTime.Now);
        item.UpdatedAt = DateTime.Now;

        await Db.SaveChangesAsync();
        return RedirectToPage("Index");
    }
}
