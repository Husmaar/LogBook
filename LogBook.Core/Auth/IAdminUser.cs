#nullable enable
using Microsoft.AspNetCore.Http;

namespace LogBook.Core.Auth
{
    /// <summary>
    /// The signed-in administrator, for code outside Razor (services, the WebSocket) so it does not parse claims itself
    /// (Docs/Concepts/Authorization.md, section 4.3). Outside a request, or when nobody is signed in, IsSignedIn is false.
    /// </summary>
    public interface IAdminUser
    {
        bool IsSignedIn { get; }

        long? MemberNumber { get; }

        /// <summary>"FirstName LastName"; what the import's audit columns want.</summary>
        string? Name { get; }

        AdminRole? Role { get; }

        /// <summary>"Local" or "Oidc".</summary>
        string? Provider { get; }
    }

    public sealed class HttpContextAdminUser : IAdminUser
    {
        private readonly IHttpContextAccessor _accessor;

        public HttpContextAdminUser(IHttpContextAccessor accessor)
        {
            _accessor = accessor;
        }

        private System.Security.Claims.ClaimsPrincipal? User => _accessor.HttpContext?.User;

        public bool IsSignedIn => User?.Identity?.IsAuthenticated == true && MemberNumber is not null;

        public long? MemberNumber => AdminPrincipal.MemberNumber(User);

        public string? Name => AdminPrincipal.Name(User);

        public AdminRole? Role => AdminPrincipal.Role(User);

        public string? Provider => AdminPrincipal.Provider(User);
    }
}
