#nullable enable
namespace LogBook.Core.Data
{
    using System;

    /// <summary>
    /// A row means "this member has the <see cref="LogBook.Core.Auth.AdminRole.Admin"/> role" (Docs/Concepts/Authorization.md,
    /// section 7). SuperAdmin is not stored; it comes from Auth:SuperAdmins in configuration.
    /// </summary>
    public partial class Admins
    {
        public long AdminId { get; set; }

        /// <summary>FK to Rowers.MemberNumber. Unique: a member is an administrator once.</summary>
        public long MemberNumber { get; set; }

        public DateTime CreatedAt { get; set; }

        /// <summary>Name of the administrator who granted the role.</summary>
        public string CreatedBy { get; set; } = string.Empty;

        public virtual Rowers Member { get; set; } = null!;
    }
}
