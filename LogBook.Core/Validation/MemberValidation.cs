#nullable enable
using System.Collections.Generic;

using LogBook.Core.Data;

namespace LogBook.Core.Validation
{
    /// <summary>
    /// The required/length rules for Rowers, shared by the admin pages and the member import so the limits
    /// are defined once. Codes are also used as reason codes for skipped import rows.
    /// </summary>
    public static class MemberValidation
    {
        public const int FornavnMaxLength = 100;
        public const int EfternavnMaxLength = 50;
        public const int MailMaxLength = 50;
        public const int BrugernavnMaxLength = 45;
        public const int EPPLicensNummerMaxLength = 45;

        public const string FornavnMangler = "FornavnMangler";
        public const string EfternavnMangler = "EfternavnMangler";
        public const string FornavnForLang = "FornavnForLang";
        public const string EfternavnForLang = "EfternavnForLang";
        public const string MailForLang = "MailForLang";
        public const string BrugernavnForLang = "BrugernavnForLang";
        public const string EPPLicensNummerForLang = "EPPLicensNummerForLang";

        public static IReadOnlyList<MemberValidationError> Validate(Rowers m) =>
            Validate(m.FirstName, m.LastName, m.Email, m.Username, m.EppLicenseNumber);

        public static IReadOnlyList<MemberValidationError> Validate(string? fornavn, string? efternavn, string? mail, string? brugernavn, string? eppLicensNummer)
        {
            var errors = new List<MemberValidationError>();

            if (string.IsNullOrWhiteSpace(fornavn))
                errors.Add(new MemberValidationError(nameof(Rowers.FirstName), FornavnMangler, null));
            else if (fornavn.Length > FornavnMaxLength)
                errors.Add(new MemberValidationError(nameof(Rowers.FirstName), FornavnForLang, FornavnMaxLength));

            if (string.IsNullOrWhiteSpace(efternavn))
                errors.Add(new MemberValidationError(nameof(Rowers.LastName), EfternavnMangler, null));
            else if (efternavn.Length > EfternavnMaxLength)
                errors.Add(new MemberValidationError(nameof(Rowers.LastName), EfternavnForLang, EfternavnMaxLength));

            if (mail?.Length > MailMaxLength)
                errors.Add(new MemberValidationError(nameof(Rowers.Email), MailForLang, MailMaxLength));
            if (brugernavn?.Length > BrugernavnMaxLength)
                errors.Add(new MemberValidationError(nameof(Rowers.Username), BrugernavnForLang, BrugernavnMaxLength));
            if (eppLicensNummer?.Length > EPPLicensNummerMaxLength)
                errors.Add(new MemberValidationError(nameof(Rowers.EppLicenseNumber), EPPLicensNummerForLang, EPPLicensNummerMaxLength));

            return errors;
        }
    }

    /// <param name="Field">The Rowers property name.</param>
    /// <param name="Code">One of the constants on <see cref="MemberValidation"/>.</param>
    /// <param name="MaxLength">Set for length errors, null for required errors.</param>
    public sealed record MemberValidationError(string Field, string Code, int? MaxLength);
}
