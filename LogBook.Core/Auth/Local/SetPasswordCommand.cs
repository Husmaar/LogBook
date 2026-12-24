#nullable enable
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;
using LogBook.Core.Validation;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Auth.Local
{
    /// <summary>
    /// "dotnet run --project LogBook -- --set-password 985814": sets a member's password from the console without
    /// starting the web host (Docs/Concepts/Authorization.md, section 5.1.2). Returns a process exit code.
    /// </summary>
    public static class SetPasswordCommand
    {
        public const string Switch = "--set-password";

        /// <summary>True when the command line asks for this command; memberNumber is then set.</summary>
        public static bool TryParse(string[] args, out long memberNumber)
        {
            memberNumber = 0;
            return args.Length >= 2
                && string.Equals(args[0], Switch, StringComparison.OrdinalIgnoreCase)
                && long.TryParse(args[1], out memberNumber);
        }

        public static async Task<int> RunAsync(IServiceProvider services, long memberNumber, Func<string?> readPassword, TextWriter output, CancellationToken cancellationToken = default)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LogBookContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Rowers>>();
            var clubName = scope.ServiceProvider.GetRequiredService<IOptions<AuthOptions>>().Value.ClubName;
            var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();

            var member = await db.Rowers.FirstOrDefaultAsync(m => m.MemberNumber == memberNumber, cancellationToken);
            if (member is null)
            {
                await output.WriteLineAsync($"Member {memberNumber} does not exist.");
                return 2;
            }

            await output.WriteAsync($"New password for {memberNumber} {AdminUserService.DisplayName(member)} (min. {PasswordValidation.MinLength} characters): ");
            var password = readPassword();
            await output.WriteLineAsync();
            var error = PasswordValidation.Validate(password, member, clubName);
            if (error is not null)
            {
                await output.WriteLineAsync(error == PasswordValidation.PasswordTooShort
                    ? $"The password must be at least {PasswordValidation.MinLength} characters."
                    : "The password must not contain the member's name, username or the club name.");
                return 3;
            }

            MemberPasswords.Set(member, hasher, password!, time.GetLocalNow().DateTime);
            member.UpdatedAt = time.GetLocalNow().DateTime;
            await db.SaveChangesAsync(cancellationToken);
            await output.WriteLineAsync("Password set.");
            return 0;
        }
    }
}
