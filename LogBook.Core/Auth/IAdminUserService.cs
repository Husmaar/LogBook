#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using LogBook.Core.Data;

namespace LogBook.Core.Auth
{
    /// <summary>
    /// The one place that answers "which admin role, if any, does this member have" (Docs/Concepts/Authorization.md,
    /// section 4.1), plus the member lookups both identity providers need and the grant/revoke of the Admin role.
    /// </summary>
    public interface IAdminUserService
    {
        /// <summary>Member numbers from Auth:SuperAdmins, as currently configured.</summary>
        IReadOnlyCollection<long> SuperAdmins { get; }

        bool IsSuperAdmin(long memberNumber);

        /// <summary>
        /// Configuration wins: a member in Auth:SuperAdmins is SuperAdmin even with an Admins row. Otherwise a row in Admins
        /// gives Admin. Otherwise null: the member has no admin role.
        /// </summary>
        Task<AdminRole?> ResolveRoleAsync(long memberNumber, CancellationToken cancellationToken = default);

        /// <summary>Finds a member by Username, Email (both case-insensitive) or MemberNumber. Null when nothing matches.</summary>
        Task<Rowers?> FindByLoginAsync(string login, CancellationToken cancellationToken = default);

        Task<Rowers?> FindByMailAsync(string mail, CancellationToken cancellationToken = default);

        Task<Rowers?> FindByExternalLoginIdAsync(string externalLoginId, CancellationToken cancellationToken = default);

        Task<Rowers?> FindByNumberAsync(long memberNumber, CancellationToken cancellationToken = default);

        /// <summary>Everybody with an admin role: the configured SuperAdmins first, then the Admins rows.</summary>
        Task<IReadOnlyList<Administrator>> ListAdministratorsAsync(CancellationToken cancellationToken = default);

        /// <summary>Adds an Admins row and logs it. The name goes to Admins.CreatedBy, only the number to the log. False when the member does not exist or already has a row.</summary>
        Task<bool> GrantAdminAsync(long memberNumber, string grantedBy, long? grantedByMemberNumber = null, CancellationToken cancellationToken = default);

        /// <summary>Removes the Admins row and logs it. False when there was no row.</summary>
        Task<bool> RevokeAdminAsync(long memberNumber, long? revokedByMemberNumber = null, CancellationToken cancellationToken = default);
    }

    /// <summary>A row on the Administrators page.</summary>
    /// <param name="RedundantRow">The member is a configured SuperAdmin and also has an Admins row, which is ignored.</param>
    public sealed record Administrator(
        long MemberNumber,
        string Name,
        string? Mail,
        AdminRole Role,
        DateTime? GrantedAt,
        string? GrantedBy,
        bool RedundantRow,
        bool MemberExists = true);
}
