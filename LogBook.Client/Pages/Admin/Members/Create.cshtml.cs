using LogBook.Core.Auth;
using LogBook.Core.Auth.Local;
using LogBook.Core.Data;
using LogBook.Core.Enums;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace LogBook.Client.Pages.Admin.Members;

public class CreateModel : AdminPageModel
{
    private readonly IPasswordHasher<Rowers> _hasher;
    private readonly IOptions<AuthOptions> _auth;

    public CreateModel(LogBookContext db, IStringLocalizer<SharedResource> localizer, IPasswordHasher<Rowers> hasher, IOptions<AuthOptions> auth)
        : base(db, localizer)
    {
        _hasher = hasher;
        _auth = auth;
    }

    public Rowers Item { get; private set; } = NewDefault();

    /// <summary>Optional Local-provider password, stored hashed (Docs/Concepts/Authorization.md, section 5.1).</summary>
    [BindProperty]
    public string? NewPassword { get; set; }

    public long NextMemberNumber { get; private set; }

    public async Task OnGetAsync()
    {
        NextMemberNumber = await NextNumberAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var item = NewDefault();
        await TryUpdateModelAsync(item, MemberRules.Prefix, MemberRules.Bindable);
        item.MemberStatus = MedlemsStatus.Medlem; // a new member is always active; the status is changed on the edit page
        MemberRules.Validate(item, this);
        MemberRules.ValidatePassword(NewPassword, item, _auth.Value.ClubName, this, nameof(NewPassword));

        if (!ModelState.IsValid)
        {
            Item = item;
            NextMemberNumber = await NextNumberAsync();
            return Page();
        }

        // MemberNumber is not database-generated (ValueGeneratedNever); hand out the next free number.
        item.MemberNumber = await NextNumberAsync();
        item.CreatedAt = item.UpdatedAt = DateTime.Now;
        if (!string.IsNullOrWhiteSpace(NewPassword))
            MemberPasswords.Set(item, _hasher, NewPassword, DateTime.Now);

        Db.Rowers.Add(item);
        await Db.SaveChangesAsync();
        return RedirectToList();
    }

    private static Rowers NewDefault() => new()
    {
        MemberStatus = MedlemsStatus.Medlem,
        PrivacyLevel = PrivatlivsNiveau.SkjulAlt,
        EmailOptInLevel = 1,
    };

    private async Task<long> NextNumberAsync() =>
        (await Db.Rowers.MaxAsync(m => (long?)m.MemberNumber) ?? 0) + 1;
}
