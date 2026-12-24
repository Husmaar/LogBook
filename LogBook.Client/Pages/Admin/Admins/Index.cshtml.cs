using LogBook.Client.Infrastructure;
using LogBook.Core.Auth;
using LogBook.Core.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace LogBook.Client.Pages.Admin.Admins;

/// <summary>
/// The Administrators page (Docs/Concepts/Authorization.md, section 2): lists everybody with an admin role and is the only
/// place the Admin role is granted or revoked. SuperAdmins come from Auth:SuperAdmins and are shown read-only.
/// </summary>
public class IndexModel : AdminPageModel
{
    private readonly IAdminUserService _users;

    public IndexModel(LogBookContext db, IStringLocalizer<SharedResource> localizer, IAdminUserService users) : base(db, localizer)
    {
        _users = users;
    }

    public IReadOnlyList<Administrator> Administrators { get; private set; } = [];

    public List<SelectListItem> Candidates { get; private set; } = [];

    public bool HasSuperAdmins => _users.SuperAdmins.Count > 0;

    [BindProperty]
    public long? MemberNumber { get; set; }

    [TempData]
    public string? Message { get; set; }

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostGrantAsync(CancellationToken cancellationToken)
    {
        if (MemberNumber is null or <= 0)
        {
            ModelState.AddModelError(nameof(MemberNumber), L["Admins_ChooseMember"]);
        }
        else if (await _users.ResolveRoleAsync(MemberNumber.Value, cancellationToken) is not null)
        {
            ModelState.AddModelError(nameof(MemberNumber), L["Admins_AlreadyAdmin"]);
        }
        else if (!await _users.GrantAdminAsync(MemberNumber.Value, ActingUserName, AdminPrincipal.MemberNumber(User), cancellationToken))
        {
            ModelState.AddModelError(nameof(MemberNumber), L["Admins_MissingMember"]);
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync();
            return Page();
        }

        Message = L["Admins_Granted"];
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRevokeAsync(long memberNumber, CancellationToken cancellationToken)
    {
        if (memberNumber == AdminPrincipal.MemberNumber(User) && !_users.IsSuperAdmin(memberNumber))
        {
            ModelState.AddModelError(string.Empty, L["Admins_CannotRevokeSelf"]);
            await LoadAsync();
            return Page();
        }

        await _users.RevokeAdminAsync(memberNumber, AdminPrincipal.MemberNumber(User), cancellationToken);
        Message = L["Admins_Revoked"];
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Administrators = await _users.ListAdministratorsAsync();
        var taken = Administrators.Select(a => a.MemberNumber.ToString()).ToHashSet();
        Candidates = (await Lookups.MembersAsync(Db)).Where(c => !taken.Contains(c.Value)).ToList();
    }
}
