#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LogBook.Core.Auth.Local
{
    /// <summary>
    /// One-off conversion of the legacy plaintext Rowers.Password (Docs/Concepts/Authorization.md, section 11, step 2):
    /// every non-empty Password without a PasswordHash is hashed into PasswordHash, PasswordSetAt is stamped and Password
    /// is blanked. Idempotent; a later release drops the column.
    /// </summary>
    public sealed class LegacyPasswordMigrationHostedService : IHostedService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly TimeProvider _time;
        private readonly ILogger<LegacyPasswordMigrationHostedService> _logger;

        public LegacyPasswordMigrationHostedService(IServiceScopeFactory scopes, TimeProvider time, ILogger<LegacyPasswordMigrationHostedService> logger)
        {
            _scopes = scopes;
            _time = time;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            try
            {
                var count = await ApplyAsync(cancellationToken);
                if (count > 0) _logger.LogInformation("Converted {Count} legacy plaintext password(s) to hashes", count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Converting legacy passwords failed");
            }
        }

        public async Task<int> ApplyAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LogBookContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Rowers>>();
            var now = _time.GetLocalNow().DateTime;

            var members = await db.Rowers
                .Where(m => m.Password != null && m.Password != "")
                .ToListAsync(cancellationToken);
            var converted = 0;
            foreach (var member in members)
            {
                if (member.PasswordHash is null)
                {
                    MemberPasswords.Set(member, hasher, member.Password!, now);
                    converted++;
                }
                else
                {
                    member.Password = null;
                }
            }
            await db.SaveChangesAsync(cancellationToken);
            return converted;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
