#nullable enable
using System;
using System.Collections.Generic;

using LogBook.Core.Data;

namespace LogBook.Core.Validation
{
    /// <summary>
    /// Password rules for the Local provider (Docs/Concepts/Authorization.md, section 5.1.1): minimum 12 characters, no
    /// composition rules, no expiry, and not containing the member's own name or the club name. Shared by the admin pages,
    /// the reset page, the bootstrap job and the console command.
    /// </summary>
    public static class PasswordValidation
    {
        public const int MinLength = 12;

        /// <summary>Error codes; the resource keys of the same name hold the texts.</summary>
        public const string PasswordTooShort = "PasswordTooShort";
        public const string PasswordContainsName = "PasswordContainsName";

        /// <summary>Returns the error code, or null when the password is acceptable.</summary>
        public static string? Validate(string? password, Rowers member, string? clubName) =>
            Validate(password, member.FirstName, member.LastName, member.Username, LocalPart(member.Email), clubName);

        public static string? Validate(string? password, params string?[] forbiddenWords)
        {
            if (password is null || password.Length < MinLength) return PasswordTooShort;

            foreach (var word in Words(forbiddenWords))
            {
                if (password.Contains(word, StringComparison.OrdinalIgnoreCase)) return PasswordContainsName;
            }
            return null;
        }

        private static IEnumerable<string> Words(string?[] values)
        {
            foreach (var value in values)
            {
                if (string.IsNullOrWhiteSpace(value)) continue;
                foreach (var word in value.Split(new[] { ' ', '-', '.', '_', '@' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (word.Length >= 3) yield return word;
                }
            }
        }

        private static string? LocalPart(string? mail)
        {
            if (string.IsNullOrWhiteSpace(mail)) return null;
            var at = mail.IndexOf('@');
            return at > 0 ? mail[..at] : mail;
        }
    }
}
