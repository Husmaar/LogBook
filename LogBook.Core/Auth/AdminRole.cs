#nullable enable
namespace LogBook.Core.Auth
{
    /// <summary>
    /// Admin rights for the /Admin area (Docs/Concepts/Authorization.md, section 4.1). The two roles allow the same things
    /// for now; SuperAdmin is reserved for site-level pages added later. The role is issued as ClaimTypes.Role with the
    /// enum name, so RequireRole and User.IsInRole work unchanged.
    /// </summary>
    public enum AdminRole
    {
        /// <summary>Granted from the admin UI (Admins table). Full access to the admin area.</summary>
        Admin = 1,

        /// <summary>Granted in configuration (Auth:SuperAdmins). Everything Admin can do; reserved for site-level pages added later.</summary>
        SuperAdmin = 2,
    }
}
