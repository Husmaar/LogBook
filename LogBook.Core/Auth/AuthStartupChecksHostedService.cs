#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LogBook.Core.Auth
{
    /// <summary>
    /// Startup warnings about the Auth configuration (Docs/Concepts/Authorization.md, section 6): an empty SuperAdmins list
    /// means nobody can grant the first Admin, and a SuperAdmin number without a member row can never log in.
    /// </summary>
    public sealed class AuthStartupChecksHostedService : IHostedService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly IOptionsMonitor<AuthOptions> _options;
        private readonly ILogger<AuthStartupChecksHostedService> _logger;

        public AuthStartupChecksHostedService(IServiceScopeFactory scopes, IOptionsMonitor<AuthOptions> options, ILogger<AuthStartupChecksHostedService> logger)
        {
            _scopes = scopes;
            _options = options;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var superAdmins = _options.CurrentValue.SuperAdmins ?? Array.Empty<long>();
            if (superAdmins.Length == 0)
            {
                _logger.LogWarning("Auth:SuperAdmins is empty. Nobody can grant the first Admin until a member number is configured.");
                return;
            }

            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<LogBookContext>();
                var existing = await db.Rowers.AsNoTracking()
                    .Where(m => superAdmins.Contains(m.MemberNumber))
                    .Select(m => m.MemberNumber)
                    .ToListAsync(cancellationToken);
                foreach (var missing in superAdmins.Except(existing))
                {
                    _logger.LogWarning("Auth:SuperAdmins names member {MemberNumber}, which does not exist in Rowers.", missing);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Checking Auth:SuperAdmins against the database failed");
            }
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
