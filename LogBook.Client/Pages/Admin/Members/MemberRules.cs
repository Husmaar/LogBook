using LogBook.Core.Data;
using LogBook.Core.Validation;

namespace LogBook.Client.Pages.Admin.Members;

internal static class MemberRules
{
    public const string Prefix = "Item";

    public static readonly System.Linq.Expressions.Expression<Func<Rowers, object?>>[] Bindable =
    [
        x => x.FirstName, x => x.LastName, x => x.Email, x => x.Username,
        x => x.MemberStatus, x => x.BirthDate, x => x.PrivacyLevel, x => x.EmailOptInLevel,
        x => x.Comment, x => x.EppLicenseNumber,
    ];

    /// <summary>The required/length rules live in Core (MemberValidation) so the member import applies the same limits.</summary>
    public static void Validate(Rowers m, AdminPageModel page)
    {
        var modelState = page.ModelState;
        var L = page.L;

        foreach (var error in MemberValidation.Validate(m))
        {
            modelState.AddModelError($"{Prefix}.{error.Field}", error.MaxLength is { } max
                ? L["MaxLength", max]
                : L["FieldRequired", L[FieldLabel(error.Field)].Value]);
        }
    }

    private static string FieldLabel(string field) => field switch
    {
        nameof(Rowers.FirstName) => "FirstName",
        nameof(Rowers.LastName) => "LastName",
        nameof(Rowers.Email) => "Mail",
        nameof(Rowers.Username) => "Username",
        nameof(Rowers.EppLicenseNumber) => "EppLicenseNumber",
        _ => field,
    };

    /// <summary>The Local-provider password rules (Core/Validation/PasswordValidation): an empty password is fine, it is optional.</summary>
    public static void ValidatePassword(string? password, Rowers m, string? clubName, AdminPageModel page, string key)
    {
        if (string.IsNullOrEmpty(password)) return;
        var error = PasswordValidation.Validate(password, m, clubName);
        if (error is null) return;
        page.ModelState.AddModelError(key, error == PasswordValidation.PasswordTooShort
            ? page.L[error, PasswordValidation.MinLength]
            : page.L[error]);
    }

    public static string DisplayName(Rowers m) => $"{m.FirstName} {m.LastName}".Trim();
}
