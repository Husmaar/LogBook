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
using Microsoft.Extensions.Options;

namespace LogBook.Core.Auth.Local
{
    /// <summary>
    /// First password for a SuperAdmin (Docs/Concepts/Authorization.md, section 5.1.2). When Auth:Local:BootstrapPassword is
    /// set, every member in Auth:SuperAdmins whose PasswordHash is null gets it, and a warning tells the operator to remove
    /// the setting and change the password. Members that already have a hash are never touched.
    /// </summary>
    public sealed class BootstrapPasswordHostedService : IHostedService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly IOptions<LocalAuthOptions> _local;
        private readonly IOptionsMonitor<AuthOptions> _auth;
        private readonly TimeProvider _time;
        private readonly ILogger<BootstrapPasswordHostedService> _logger;

        public BootstrapPasswordHostedService(
            IServiceScopeFactory scopes,
            IOptions<LocalAuthOptions> local,
            IOptionsMonitor<AuthOptions> auth,
            TimeProvider time,
            ILogger<BootstrapPasswordHostedService> logger)
        {
            _scopes = scopes;
            _local = local;
            _auth = auth;
            _time = time;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var password = _local.Value.BootstrapPassword;
            if (string.IsNullOrEmpty(password)) return;

            try
            {
                var count = await ApplyAsync(password, cancellationToken);
                _logger.LogWarning(
                    "Auth:Local:BootstrapPassword is set and was applied to {Count} SuperAdmin(s) without a password. Remove the setting and change the password.",
                    count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Applying Auth:Local:BootstrapPassword failed");
            }
        }

        /// <summary>Returns how many members got the password.</summary>
        public async Task<int> ApplyAsync(string password, CancellationToken cancellationToken)
        {
            var superAdmins = _auth.CurrentValue.SuperAdmins ?? Array.Empty<long>();
            if (superAdmins.Length == 0) return 0;

            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LogBookContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Rowers>>();

            var members = await db.Rowers
                .Where(m => superAdmins.Contains(m.MemberNumber) && m.PasswordHash == null)
                .ToListAsync(cancellationToken);
            foreach (var member in members)
            {
                MemberPasswords.Set(member, hasher, password, _time.GetLocalNow().DateTime);
            }
            await db.SaveChangesAsync(cancellationToken);
            return members.Count;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
