# Authentication and authorization for the admin area

## Abstract

Today every page under `/Admin` is open to anyone who knows the URL, and the only trace of a login
concept is a plaintext `Kodeord` column (now `Password`) on the members table (`Rowers`) that the admin pages write to but nothing reads.
This document describes how to lock the admin area down. The design has two halves. The first half is
the same for every installation: ASP.NET Core's cookie authentication and policy-based authorization
protect the whole `/Admin` folder, and admin rights are expressed as two *roles*. `SuperAdmin` is a
list of member numbers in `appsettings.json`, so it survives any database state and needs no
bootstrapping; `Admin` is granted to members from the admin UI and stored in a new `Admins` table. The
two roles allow the same things for now; `SuperAdmin` is reserved for site-level pages (SiteLog,
settings) added later. Every admin page keeps working unchanged because the check lives in `Program.cs`
and on `AdminPageModel`. The second half is *where the identity comes from*, and here the design offers
two interchangeable providers, selected by configuration exactly like `Database:Provider` and
`Import:Source`. The **Local** provider is built into the solution: a username/password login page
against `Rowers.Username` and a properly hashed password, with a reset-by-mail flow and lockout.
The **SSO** provider delegates the login to an external identity provider over OpenID Connect
(Microsoft Entra ID, Google Workspace, or any other OIDC server such as Keycloak or Authentik) and maps
the returned e-mail or subject id to a member. Both providers end in the same place: a signed-in
`ClaimsPrincipal` with a member-number claim and a role claim, so the pages, the API and the audit log
never need to know how the user logged in. The public log book client in the boathouse stays open. A
migration path from the legacy plaintext passwords and a test strategy close the document. The design is
implemented; section 13 lists where the code departs from the text. New identifiers (tables, columns, enums, settings, resource keys) are English;
the tables, the `Rowers` columns and the C# entities have since been renamed to English, and this text uses
the new names (`Medlemmer` is now `Rowers`, `Medlemsnr` is `MemberNumber`; mapping in `Docs/DB.md`).

## Introduction

Logbogen has two faces. The log book client at the site root is a kiosk in the boathouse: members walk
up, pick their name and a boat, and go rowing. It must never ask for a password. The admin area under
`Logbogen/Pages/Admin` (Razor Pages on `AdminPageModel`; "Admin.Logbogen" in this document means that
folder) is where a handful of board members maintain members, boats, destinations, reservations and run
the member import. That is what needs protecting.

Three places in the code already anticipate this:

- `Program.cs` has a comment next to `AddRazorPages` saying the folder should be protected with
  `options.Conventions.AuthorizeFolder("/Admin")` once authentication exists.
- `AdminPageModel` says the same in its summary.
- `Pages/Admin/Members/Import.cshtml.cs` already writes `User.Identity?.Name ?? "admin"` into the
  import's audit trail, so it will pick up the real name as soon as a principal exists.

The database also carries two leftovers from the old PHP/Composite C1 site: `Rowers.Username` /
`Rowers.Password` (45 characters each, plaintext) and `SiteLog.Brugernavn` / `SiteLog.Kodeord`, plus
`LogStatusKoder` values such as `ForkertPWUSR`, `PasswordReset` and `FacebookLogin`. The concept
reuses what is sound (the username column, the log codes) and retires what is not (plaintext passwords,
passwords in the log).

Not involved: the `Permissions` / `PermissionTypes` tables. They hold the *boat* permissions ("released
in inrigger", "may row a single scull") that the log book client checks when a member picks a boat.
They say nothing about who may administer the site and are not touched by this design.

## 1. Goals

- The whole `/Admin` folder and every API endpoint that writes data on behalf of the admin area require
  a signed-in user with an admin role. Unauthenticated requests are sent to a login page;
  authenticated users without a role get the existing `AccessDenied` page.
- Two levels of trust, kept apart by where they are granted:
  - `SuperAdmin` is granted by the operator in configuration. It cannot be given or taken away from the
    UI, cannot be lost to a bad database write, and is what gets a fresh installation started.
  - `Admin` is granted by a `SuperAdmin` or another `Admin` from the admin UI and is **data about the
    member**, stored in the database.
- Two identity providers, **one active per installation**, chosen in `appsettings.json`:
  - `Local`: username and password stored in Logbogen. Works for every club with no outside dependency.
  - `Oidc`: single sign-on with an external identity provider over OpenID Connect. Works for clubs that
    already have Microsoft 365 / Google Workspace accounts for their board, or run their own IdP.
- Everything downstream of the login (pages, API, audit log, layout) is provider-independent.
- The log book client, its API reads and writes, and its WebSocket keep working without any login.
- Secure by default: hashed passwords, lockout, anti-forgery, HTTPS-only cookies, no secrets in the
  repository.

Non-goals (for now): member self-service login in the public client, per-club tenancy (the site runs one
club; the old `klubID` columns were removed), API keys for third-party integrations, and two-factor
authentication for the Local provider. Section 10 notes how each would fit later.

## 2. Where the code lives

| Location | Content |
|---|---|
| `Logbogen.Core/Auth/` | Provider-independent parts: `AdminRole` enum, `Admins` entity + `LogbogenContext` mapping, `IAdminUserService` (find member, resolve role from configuration + table, record login), `LogbogenClaims` (claim type constants), `Policies`, `AuthOptions`, the DI extension `AddLogbogenAuth`. |
| `Logbogen.Core/Auth/Local/` | `LocalAuthOptions`, `LocalSignInService` (verify password, lockout counters, reset tokens), `BootstrapPasswordHostedService`. |
| `Logbogen.Core/Auth/Oidc/` | `OidcAuthOptions`, `OidcClaimsMapper` (external claims to member + role). |
| `LogBook.Core/Migrations/…_InitialCreate.cs` | New `Admins` table and the password/lockout/external-login columns on `Rowers` (section 7). |
| `Logbogen.Core/Enums/LogStatusKoder.cs` | New codes 33–38 for login events (section 8). |
| `Logbogen/Pages/Account/` | `Login`, `Logout`, `ForgotPassword`, `ResetPassword`, `AccessDenied` (the current `Logbook/AccessDenied` moves here and keeps its old route). With the Local provider `Login` is the form the cookie's `LoginPath` points to. With Oidc an unauthenticated request is challenged straight to the identity provider (it is the default challenge scheme), and `Login` is only a one-button "Log ind med …" page for people who navigate to it by hand. |
| `Logbogen/Pages/Admin/Admins/Index.cshtml(.cs)` | List the current administrators (both roles), grant and revoke `Admin`. Its own item in the admin menu (`/Admin/Admins`). This page is the only way `Admin` is granted. |
| `Logbogen/Pages/Shared/_AdminLayout.cshtml` | Shows the signed-in name and role and a *Log ud* button. |
| `Logbogen/Program.cs` | `builder.Services.AddLogbogenAuth(builder.Configuration)`, `AuthorizeFolder("/Admin", Policies.AdminArea)`, `app.UseAuthentication()` / `app.UseAuthorization()` between `UseRouting` and the endpoint mappings. |
| `Logbogen/appsettings*.json` | The `Auth` section, including `SuperAdmins` (section 6). |
| `Logbogen/Resources/SharedResource*.resx` | Texts for login, reset mail, the administrators page and the error pages (`Auth_*`, `Admins_*`). |
| `Logbogen.API/Controllers/*` | `[Authorize(Policy = Policies.AdminArea)]` on admin-only write actions (section 5.3). |
| `Logbogen.Tests/Auth/` | xUnit tests for role resolution and policies, password hashing/lockout, claim mapping, and `WebApplicationFactory` tests for the redirect rules (section 9). |

Core gets the model, the services and the DI switch so a future console tool (for example "set a
password") can reuse them without the web host, mirroring how the import is placed.

## 3. Overview

```mermaid
flowchart LR
    subgraph Providers["Identity provider (one active, Auth:Provider)"]
        L[Local<br/>Pages/Account/Login<br/>password vs PasswordHash]
        O[Oidc<br/>external IdP<br/>Entra ID / Google / Keycloak]
    end
    L --> R[Role resolution<br/>IAdminUserService]
    O --> M[OidcClaimsMapper<br/>email / sub → member]
    M --> R
    CFG[/appsettings<br/>Auth:SuperAdmins/] --> R
    DB[(Rowers<br/>Admins)] --> R
    DB --> M
    DB --> L
    R --> P[ClaimsPrincipal<br/>member number, name, role]
    P --> C[Cookie<br/>.Logbogen.Admin]
    C --> A["AuthorizeFolder('/Admin')<br/>+ policies"]
    A --> UI[Pages/Admin/*]
    A --> API[Admin-only API writes]
    UI --> S[(SiteLog)]
    K[Log book client<br/>API reads, kiosk writes, WebSocket] -. no login .-> DB
```

The important seam is the `ClaimsPrincipal`. Whichever provider is active, the result of a successful
login is a cookie holding the same five things: the member number, the display name, the e-mail, the
provider name and the role. From then on ASP.NET Core's standard authorization does the work, and no
page or controller contains provider-specific code.

## 4. Roles and policies

### 4.1 Roles

Two roles, declared as an enum in Core so they can be used in attributes, the import and tests alike:

```csharp
// Logbogen.Core/Auth/AdminRole.cs
public enum AdminRole
{
    /// <summary>Granted from the admin UI (Admins table). Full access to the admin area.</summary>
    Admin = 1,
    /// <summary>Granted in configuration (Auth:SuperAdmins). Everything Admin can do; reserved for site-level pages added later.</summary>
    SuperAdmin = 2,
}
```

The two roles allow the same things for now. The distinction exists so that pages added later (a
`SiteLog` viewer, site settings, data exports) can be restricted to `SuperAdmin` by giving them one
attribute, without touching the existing pages or re-granting anyone's rights.

**Where each role comes from.** `IAdminUserService.ResolveRole(memberNumber)` is the single place that
answers "which role, if any, does this member have", and both providers call it after identifying the
member:

1. If the member number is in `Auth:SuperAdmins`, the role is `SuperAdmin`. Configuration wins; a row in
   `Admins` for the same member is ignored (and shown as redundant on the administrators page).
2. Otherwise, if the member has a row in `Admins`, the role is `Admin`.
3. Otherwise the member has no admin role and is treated like a wrong password (Local) or rejected
   (Oidc).

`Auth:SuperAdmins` is read through `IOptionsMonitor<AuthOptions>`, so an edit to `appsettings.json`
(which is loaded with `reloadOnChange: true`) takes effect at the next cookie revalidation (section 5.4)
without a restart.

Putting `SuperAdmin` in configuration has three consequences worth stating:

- A fresh installation needs no bootstrap step for roles. The operator writes their own member number
  into `SuperAdmins` before the first start. With the Local provider they still need a password, which
  is section 5.1.2.
- Nobody can lock the operator out from the UI, by accident or on purpose, and a restored or emptied
  database does not lose the role.
- Adding a `SuperAdmin` is a deployment action, not a click. That is intended: the role is for the one or
  two people who run the installation, not for the board.

`Admin` is only ever granted by a signed-in administrator on the *Administrators* page. Neither the
member import (Conventus groups) nor the identity provider (group or role claims) can grant or revoke
it; those systems know who is on the board, but who may edit the log book is a decision taken in
Logbogen.

### 4.2 Policies

```csharp
// Logbogen.Core/Auth/Policies.cs
public static class Policies
{
    /// <summary>Any admin role. The whole /Admin folder and admin-only API writes.</summary>
    public const string AdminArea = "AdminArea";
    /// <summary>SuperAdmin only: the SiteLog viewer (Pages/Admin/Site/Log) and future site settings.</summary>
    public const string SuperAdmin = "SuperAdmin";
}

// Logbogen.Core/Auth/ServiceCollectionExtensions.cs (excerpt)
services.AddAuthorizationBuilder()
    .AddPolicy(Policies.AdminArea,  p => p.RequireRole(nameof(AdminRole.Admin), nameof(AdminRole.SuperAdmin)))
    .AddPolicy(Policies.SuperAdmin, p => p.RequireRole(nameof(AdminRole.SuperAdmin)));
```

- `AuthorizeFolder("/Admin", Policies.AdminArea)` in `Program.cs` covers every page in one line.
  `AdminPageModel` additionally gets `[Authorize(Policy = Policies.AdminArea)]` as belt-and-braces
  for anyone who mounts an admin page outside the folder.
- No individual admin page carries an attribute today. A future `SuperAdmin`-only page adds
  `[Authorize(Policy = Policies.SuperAdmin)]` to its page model, and `_AdminLayout.cshtml` hides its
  menu entry with `IAuthorizationService.AuthorizeAsync(User, Policies.SuperAdmin)`. Hiding is a
  courtesy; the policy on the page is the actual guard.

### 4.3 Claims

```csharp
// Logbogen.Core/Auth/LogbogenClaims.cs
public static class LogbogenClaims
{
    public const string MemberNumber = "logbogen:membernumber";
    public const string Provider     = "logbogen:provider";   // "Local" or "Oidc"
    public const string ExternalId   = "logbogen:externalid"; // OIDC issuer|subject, when Oidc
    // ClaimTypes.Name, ClaimTypes.Email and ClaimTypes.Role are the standard ones.
}
```

The role is issued as `ClaimTypes.Role` with the enum name, so `RequireRole` and `User.IsInRole` work
unchanged. `Name` is "FirstName LastName", which is what the import's audit trail and
`SiteLog.Brugernavn` want.

An `IAdminUser` abstraction (`MemberNumber`, `Name`, `Role`) wraps `HttpContext.User` for code outside
Razor (services, the WebSocket) so it does not parse claims itself.

## 5. Authentication providers

The cookie is the only authentication scheme that *authorization* ever sees. The Local provider issues it
itself after a password check; the Oidc provider issues it in the OIDC middleware's sign-in callback.
Both use ASP.NET Core's built-in cookie handler with the same settings:

```csharp
services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = ".Logbogen.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;          // Strict breaks the OIDC return trip
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(authOptions.SessionHours);   // default 8
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = AdminCookieEvents.RevalidateRoleAsync; // section 5.4
    });
```

### 5.1 Local provider (`Auth:Provider = "Local"`)

What it is: a login form at `/Account/Login` with username and password, checked against the member's
row. No external dependency, so it is the default and the one the test database uses.

Why not ASP.NET Core Identity: Identity brings its own seven tables, its own user type and its own UI.
Logbogen already has the user table (`Rowers`) and wants the admin pages to stay plain Razor Pages.
The parts of Identity that are worth having are available as standalone pieces and are used directly:

- `Microsoft.AspNetCore.Identity.PasswordHasher<T>` for hashing (PBKDF2, salted, versioned, upgrades
  itself when the defaults change). The hash is ~85 characters, hence the new `PasswordHash` column
  (`nvarchar(200)`) instead of the 45-character `Password`.
- `IDataProtector` (already in the framework) for the time-limited password-reset token in the mail
  link, so no token table is needed.

Flow:

1. `GET /Account/Login?returnUrl=/Admin/Members` renders the form (username, password, anti-forgery).
2. `POST` looks the member up by `Username` (case-insensitive) **or** by `Email`, so the username
   column is optional. Members without `PasswordHash`, with `MemberStatus = Udmeldt`, or whose role
   resolves to none (section 4.1) are rejected with the same generic message as a wrong password, to
   avoid leaking which accounts exist.
3. Lockout: `FailedLoginAttempts` is incremented on failure; after `Auth:Local:MaxFailedAttempts`
   (default 5) the account is locked for `LockoutMinutes` (default 15) via `LockedOutUntil`. Success
   resets the counter.
4. On success the principal is built from the member and its resolved role, the cookie is issued,
   `LastLoginAt` is stamped and a `SiteLog` row with `LoginSucceeded` is written. `SiteLog.Kodeord` is
   never written again.
5. Forgot password: `POST /Account/ForgotPassword` with the mail address. If the mail matches a member
   with an admin role, a link with a data-protected token (member number + `PasswordSetAt` timestamp,
   valid for `ResetTokenHours`, default 2) is sent through `IMailService`. The response is identical
   whether or not a member matched. `ResetPassword` validates the token, enforces the password rules
   (section 5.1.1) and stores a new hash, which also invalidates the token because `PasswordSetAt`
   changes.
6. Administrators set or clear another member's password from `Members/Edit` as today, except the page
   now hashes it.

`IMailService` exists in Core but is commented out in `Program.cs`; the reset flow is the first real
consumer and is the reason to wire it up (SMTP settings under `Mail:` in configuration). The SMTP
credentials are added later; until then `ForgotPassword` is not linked from the login page and an
administrator sets a new password from `Members/Edit` (step 6).

#### 5.1.1 Password rules

Minimum 12 characters, no composition rules, no expiry, and a check against the member's own name and
the club name. This follows current NIST guidance and keeps the UI to one validation message. The rule
lives in `Logbogen.Core/Validation/PasswordValidation.cs` next to `MemberValidation` so the admin page
and the reset page share it.

#### 5.1.2 First password for a SuperAdmin

Roles need no bootstrapping (section 4.1), but with the Local provider a configured `SuperAdmin` whose
member row has no `PasswordHash` still cannot log in. Two complementary options:

- `Auth:Local:BootstrapPassword` in configuration (user-secrets or environment, never the committed
  file). On startup, every member listed in `SuperAdmins` whose `PasswordHash` is null gets this
  password hashed and stored, and a warning is logged telling the operator to remove the setting and
  change the password. Members that already have a hash are never touched, so leaving the setting in
  by mistake does not reset anything.
- A `dotnet run --project Logbogen -- --set-password 985814` style command for later rescues,
  implemented in Core so it does not start the web host; it prompts for the password on the console.

With the Oidc provider neither is needed: the `SuperAdmin` logs in at the identity provider and is
matched by mail the first time (section 5.2.1).

### 5.2 OIDC / SSO provider (`Auth:Provider = "Oidc"`)

What it is: the login button sends the browser to an external identity provider; the provider
authenticates the user (with whatever it demands: password, MFA, passkey) and returns an ID token;
Logbogen maps that token to a member and issues its own cookie. Logbogen never sees a password.

Why OpenID Connect specifically: it is the one protocol every candidate speaks. Microsoft Entra ID (for
clubs on Microsoft 365), Google Workspace, Keycloak, Authentik, Auth0 and Zitadel all expose a standard
discovery document, so `Microsoft.AspNetCore.Authentication.OpenIdConnect` handles all of them with only
configuration differences. SAML is deliberately out of scope; every SAML-capable IdP also does OIDC.

Registration:

```csharp
services.AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie(/* as above */)
    .AddOpenIdConnect(options =>
    {
        options.Authority = oidc.Authority;              // e.g. https://login.microsoftonline.com/{tenant}/v2.0
        options.ClientId = oidc.ClientId;
        options.ClientSecret = oidc.ClientSecret;        // from secrets / environment
        options.ResponseType = OpenIdConnectResponseType.Code;   // code flow + PKCE
        options.UsePkce = true;
        options.CallbackPath = "/signin-oidc";
        options.SignedOutCallbackPath = "/signout-callback-oidc";
        options.Scope.Clear();
        foreach (var s in new[] { "openid", "profile", "email" }.Concat(oidc.ExtraScopes)) options.Scope.Add(s);
        options.GetClaimsFromUserInfoEndpoint = true;
        options.SaveTokens = false;                      // nothing calls the IdP afterwards
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = "name";
        options.Events.OnTokenValidated = OidcClaimsMapper.OnTokenValidatedAsync;   // section 5.2.1
    });
```

#### 5.2.1 Mapping an external identity to a member

`OnTokenValidated` is where the external user becomes a Logbogen user. The incoming principal has `sub`
(stable per IdP), `email` and `name`. The mapper runs in this order and stops at the first hit:

1. `Medlemmer.ExternalLoginId == "{issuer}|{sub}"`. Stable even if the member changes e-mail.
2. `Rowers.Email == email` (case-insensitive) **and** the member's role resolves to `Admin` or
   `SuperAdmin` (section 4.1). On a hit, `ExternalLoginId` is written so step 1 catches the member next
   time. Matching by mail is only accepted when the IdP reports the mail as verified (`email_verified`,
   or always for Entra ID and Google Workspace tenants, which own their domains).
3. No match: the login is rejected with `context.Fail(...)` and the user lands on `AccessDenied` with a
   text saying which e-mail was tried, so an administrator can fix the member's mail. A `SiteLog` row
   `LoginRejected` records the attempt.

The role is resolved exactly like the Local provider, so an SSO user still has to be a configured
`SuperAdmin` or have an `Admins` row before step 2 succeeds. Group and role claims from the IdP are
ignored: the identity provider answers *who this is*, Logbogen answers *what they may do*.

The mapper replaces the incoming principal with one built the same way as the Local provider's, so the
cookie contents are identical across providers.

#### 5.2.2 Provider notes

| IdP | Authority | Notes |
|---|---|---|
| Microsoft Entra ID | `https://login.microsoftonline.com/{tenantId}/v2.0` | Register a web app, redirect URI `https://{host}/signin-oidc`. Use `{tenantId}`, not `common`, so only the club's tenant is accepted. |
| Google Workspace | `https://accounts.google.com` | Add `hd` (hosted domain) check in the mapper via `Auth:Oidc:AllowedDomains` because Google issues tokens for any Google account. |
| Keycloak / Authentik / Zitadel | `https://{host}/realms/{realm}` etc. | Self-hosted. Only the standard `openid profile email` scopes are needed. |

Logout: `/Account/Logout` signs out of the cookie and, when `Auth:Oidc:SignOutOfProvider` is true, also
sends the browser to the IdP's end-session endpoint. Default is false, because board members usually
want to stay signed in to Microsoft 365.

### 5.3 The API and the WebSocket

The controllers under `/api` serve the log book client, which must stay anonymous, so the API is not
blanket-protected. Instead:

- **Read actions** (`GET` on members, boats, boat types, destinations, trips) stay anonymous (no
  attribute, no fallback policy).
- **Write actions that only the admin area should trigger** get `[Authorize(Policy = Policies.AdminArea)]`.
  Today the admin pages write through EF directly, so this mainly covers future admin AJAX calls.
- **Write actions the kiosk needs** (start/end a trip, report damage, add a participant) remain
  anonymous. They are the log book's purpose, and a boathouse kiosk cannot hold a personal cookie.
  Their existing safety net is the `LogbookWebSockets` broadcast and the `SiteLog`.
- No `FallbackPolicy` is set, precisely so new API actions default to anonymous like the kiosk needs;
  a code-review rule, backed by a test (section 9), lists the write actions that must carry a policy.
- The WebSocket endpoint is read-only broadcast and stays open.

If the kiosk's API is ever exposed beyond the club's network, a separate scheme (a per-kiosk API key
header) is the right tool; it is listed under section 10 and does not touch the admin design.

**The statistics API** (`/api/statistics`, `Docs/StatisticsApi.md`) is the one part of `/api` that is
not for the kiosk: read-only statistics for the club's website. It uses exactly that separate scheme,
`ApiKey` (`Logbogen.Core/Auth/ApiKey`), which authenticates an `X-Api-Key` header against
`StatisticsApi:ApiKeys` in constant time and issues a principal with only an `ApiClient` claim. The
`StatisticsApi` policy names that scheme alone, so an admin cookie does not open the statistics API and a
key does not open the admin area. Every controller in `Controllers/Statistics` carries the policy, checked by
`ApiAuthorizationConventionTests`.

### 5.4 Keeping the cookie honest

The role is copied into the cookie at login. When an `Admins` row is removed, or a member number is
added to or removed from `SuperAdmins`, the person's cookie would still carry the old role for up to
eight hours. `OnValidatePrincipal` therefore re-resolves the role (section 4.1) every
`Auth:RevalidateMinutes` (default 5), rewrites the principal if it differs, and rejects the principal
(forcing a fresh login) if the member no longer has a role, has `Udmeldt` status, or has `PasswordSetAt`
newer than the cookie's issue time (password changed elsewhere). The check is one indexed read plus an
in-memory lookup and is skipped on static-file requests.

### 5.5 The member import

The import keeps turning Conventus groups into boat permissions (`PermissionTypes.ExternalGroup`),
and that is all it does with groups. It never reads or writes `Admins`, and it never touches the new
password and login columns on `Rowers`, in line with its field-ownership rule: it only writes the
columns it owns.

## 6. Configuration and registration

```json
"Auth": {
  "Provider": "Local",
  "SuperAdmins": [ 985814 ],
  "SessionHours": 8,
  "RevalidateMinutes": 5,
  "Local": {
    "MaxFailedAttempts": 5,
    "LockoutMinutes": 15,
    "ResetTokenHours": 2,
    "BootstrapPassword": ""
  },
  "Oidc": {
    "Authority": "",
    "ClientId": "",
    "ClientSecret": "",
    "ExtraScopes": [],
    "AllowedDomains": [],
    "SignOutOfProvider": false,
    "DisplayName": "Microsoft 365"
  }
},
"Mail": {
  "From": "logbog@amagerroogkajakklub.dk",
  "Smtp": { "Host": "", "Port": 587, "User": "", "Password": "" }
}
```

`SuperAdmins` is a list of `Rowers.MemberNumber` values. It is not a secret and belongs in the
committed `appsettings.json` (or the server's `appsettings.Production.json`), where a change is visible
in version control. An empty list is allowed, but the site logs a warning at startup because nobody can
then grant the first `Admin`.

`ClientSecret`, `BootstrapPassword` and `Mail:Smtp:Password` are empty in the committed file and
supplied through `dotnet user-secrets` in development and environment variables
(`Auth__Oidc__ClientSecret`, …) in production, as the import document already prescribes for the
Conventus key. The `Mail` section is shown for completeness; the SMTP credentials are added in a later
stage, and until then the password-reset mail is simply not sent (section 5.1).

Registration follows the `Import:Source` switch: one call, fail fast.

```csharp
// Logbogen.Core/Auth/ServiceCollectionExtensions.cs
public static IServiceCollection AddLogbogenAuth(this IServiceCollection services, IConfiguration configuration)
{
    var section = configuration.GetSection(AuthOptions.SectionName);
    services.Configure<AuthOptions>(section);           // includes SuperAdmins; read via IOptionsMonitor
    services.AddScoped<IAdminUserService, AdminUserService>();
    services.AddHttpContextAccessor();
    services.AddScoped<IAdminUser, HttpContextAdminUser>();
    AddPolicies(services);

    var cookies = services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(ConfigureCookie(section));

    switch (section["Provider"]?.Trim().ToLowerInvariant())
    {
        case null or "" or "local":
            services.Configure<LocalAuthOptions>(section.GetSection("Local"));
            services.AddScoped<IPasswordHasher<Rowers>, PasswordHasher<Rowers>>();
            services.AddScoped<LocalSignInService>();
            services.AddHostedService<BootstrapPasswordHostedService>();
            break;
        case "oidc":
            services.Configure<OidcAuthOptions>(section.GetSection("Oidc"));
            cookies.AddOpenIdConnect(ConfigureOidc(section.GetSection("Oidc")));
            services.AddScoped<OidcClaimsMapper>();
            break;
        default:
            throw new InvalidOperationException(
                $"Unsupported Auth:Provider '{section["Provider"]}'. Supported values are 'Local' and 'Oidc'.");
    }
    return services;
}
```

`Program.cs` changes are four lines: the `AddLogbogenAuth` call, `AuthorizeFolder("/Admin",
Policies.AdminArea)` inside `AddRazorPages`, and `app.UseAuthentication(); app.UseAuthorization();`
after `UseRouting()` and before `MapControllers()`. `Logbogen.Core.csproj` gains
`Microsoft.AspNetCore.Authentication.OpenIdConnect` (the cookie handler and `PasswordHasher` are in
the shared framework, which Core already references through `Microsoft.AspNetCore.App`).

## 7. Database changes

One migration, `Admins`. New identifiers are English; the foreign key points at
`Rowers.MemberNumber` (Danish-named `Medlemmer.Medlemsnr` when the migration was written).

**New table `Admins`** (a row means "this member has the `Admin` role"; `SuperAdmin` is not stored)

| Column | Type | Notes |
|---|---|---|
| `AdminId` | bigint identity PK | |
| `MemberNumber` | bigint FK → `Rowers.MemberNumber`, `DeleteBehavior.Restrict` | Unique |
| `CreatedAt` | datetime | |
| `CreatedBy` | nvarchar(100) | Name of the administrator who granted the role |

**New columns on `Rowers`**

| Column | Type | Notes |
|---|---|---|
| `PasswordHash` | nvarchar(200) null | Replaces `Password` |
| `PasswordSetAt` | datetime null | When the hash was last set; invalidates cookies and reset tokens |
| `ExternalLoginId` | nvarchar(200) null, unique filtered index | `{issuer}|{sub}` from OIDC |
| `FailedLoginAttempts` | int not null default 0 | Lockout counter |
| `LockedOutUntil` | datetime null | Lockout end |
| `LastLoginAt` | datetime null | |

**Legacy columns.** `Rowers.Password` and `SiteLog.Kodeord` are dropped after the one-time
conversion in section 11, and the `NewPassword` handling in `Members/Create` and `Members/Edit` writes
`PasswordHash` instead. `Username` stays and is used as the Local login name.

## 8. Logging

Every login-related event goes through `ILogger` to the `SystemLog` table (`Docs/Concepts/Logging.md`), with the member
number where known. Names, e-mail addresses, IP addresses, the login name that was typed and passwords are never logged:

| Code | Name | When |
|---|---|---|
| 33 | `LoginSucceeded` | Successful login (both providers) |
| 34 | `LoginFailed` | Wrong password or unknown user (Local) |
| 35 | `LoginRejected` | OIDC login succeeded at the IdP but no member matched or no role |
| 36 | `LoginLockedOut` | Attempt against a locked account |
| 37 | `Logout` | |
| 38 | `AdminChanged` | `Admin` granted or revoked, with the target member and the acting user |

Changes to `SuperAdmins` are configuration changes and are tracked by version control and deployment,
not by the `SystemLog`. The existing `ForkertPWUSR` (1) and `PasswordReset` (28) codes are reused for
their original purpose (wrong credentials in a form, password reset mail sent / completed). The acting
administrator is logged by member number.

## 9. Testing

`Logbogen.Tests/Auth/` with the same xUnit + SQLite set-up as the import tests, plus
`Microsoft.AspNetCore.Mvc.Testing` for host-level tests:

- **Role resolution.** Member in `SuperAdmins` → `SuperAdmin` even with an `Admins` row; member with an
  `Admins` row only → `Admin`; neither → none; change to `SuperAdmins` via `IOptionsMonitor` is picked
  up without restart.
- **Policies.** `Admin` and `SuperAdmin` pass `AdminArea`; only `SuperAdmin` passes `SuperAdmin`; no
  role fails both.
- **Local sign-in.** Correct password, wrong password, lockout after N attempts, unlock after the
  window, `Udmeldt` member rejected, member without a role rejected, reset token round trip and expiry,
  reset token invalidated by a password change, `BootstrapPassword` applied only to `SuperAdmins`
  without a hash.
- **Claims mapping.** OIDC principal matched by external id, by verified mail, rejected on unverified
  mail, rejected on no role, `AllowedDomains` enforced, group and role claims in the token ignored.
- **Cookie revalidation.** `Admins` row removed → redirected to login after `RevalidateMinutes`; member
  added to `SuperAdmins` → next request carries `SuperAdmin`.
- **Routing.** With `WebApplicationFactory`: anonymous `GET /Admin/Members` → 302 to `/Account/Login`
  with `returnUrl`; `Admin` → 200; `GET /` and `GET /api/medlemmer` → 200 anonymously. A reflection
  test asserts every non-GET controller action either carries an `Authorize` policy or appears in an
  explicit allow-list of kiosk actions, so a new write endpoint cannot be forgotten.
- **Import.** An import run leaves `Admins` and the login columns on `Rowers` untouched.

The OIDC provider itself is not exercised end-to-end in unit tests (it needs a browser round trip);
the mapper is tested with hand-built principals, and a manual checklist against a Keycloak container
(login, logout, rejected mail) is added to this document when the provider is implemented.

## 10. Later

- **SuperAdmin-only pages.** A `SiteLog` viewer and site settings under `/Admin/System`, each page
  model carrying `[Authorize(Policy = Policies.SuperAdmin)]`. This is the reason the role exists.
- **Two-factor for Local.** TOTP via `Rfc6238AuthenticationService` from the Identity packages, a
  `TotpSecret` column, and one more step in the login page. Only relevant if a club without SSO wants it;
  SSO clubs get MFA from their IdP.
- **Passkeys / WebAuthn for Local.** Would remove passwords entirely. Wait for the framework's built-in
  support to stabilise.
- **Per-kiosk API key** for the log book client when it is not on the club's own network: an
  `X-Logbogen-Kiosk` header checked by a second authentication scheme; the admin design is unaffected.
- **Member self-service** in the public client (see own trips, change privacy level). Would reuse the
  Local provider's login page with a `Member` role and member-level policies; the cookie design already
  allows it.
- **Multi-club**: the data tables and `Admins` would gain a club column, `SuperAdmins` would stay global, and
  policies would gain a club requirement.
- **Both providers at once** (local fallback plus SSO). Technically a second button on the login page;
  deliberately not in scope because it doubles the attack surface for a club that chose SSO.

## 11. Migration path from today

1. Write the operator's member number into `Auth:SuperAdmins` and ship the migration with
   `PasswordHash` and `Admins`, keeping `Password` for one release.
2. On first start, a one-off hosted job hashes every non-empty `Password` into `PasswordHash`, sets
   `PasswordSetAt`, and blanks `Password`. Those members can then log in with their old password once the
   Local provider is on, **if** they also resolve to a role. A `SuperAdmin` without a password uses
   `BootstrapPassword` (section 5.1.2).
3. Grant `Admin` to the board from the *Administrators* page.
4. Turn on `AuthorizeFolder` (it is a one-line change, but it is the point at which the admin area
   closes, so it goes in its own commit).
5. Next release: drop `Rowers.Password` and `SiteLog.Kodeord`.
6. A club that wants SSO flips `Auth:Provider` to `Oidc`, fills in `Authority`/`ClientId`/`ClientSecret`,
   and makes sure the administrators' `Email` in Logbogen matches their SSO mail. The first login per
   person binds `ExternalLoginId`; after that mail changes do not matter. Local passwords are ignored but
   kept, so flipping back is a configuration change.

## 12. Decisions

Settled while reviewing this concept:

- **No rights from Conventus or the identity provider.** Earlier drafts let the import or an IdP group
  claim grant `Admin`. Rejected: `Admin` is granted by a human on the *Administrators* page, and
  `SuperAdmin` in configuration. Conventus and the IdP only identify people.
- **Mail comes later.** The password-reset flow is designed (section 5.1) but the SMTP credentials are
  added in a later stage. Until then administrators set passwords from `Members/Edit`.
- **`SuperAdmins` is keyed by member number**, not mail address. The member number is the stable primary
  key, and a `SuperAdmin` must be a member anyway to be named in the `SiteLog`.

## 13. Implementation notes

Implemented in October 2026 (migration `Admins`, since squashed into `InitialCreate`). Where the code departs from or adds to the
text above:

- **Legacy column kept.** `Rowers.Password` is still in the schema (section 11,
  step 1). `LegacyPasswordMigrationHostedService` hashes every non-empty `Password` into `PasswordHash` on
  startup and blanks it; the column is dropped in a later migration (step 5). `SiteLog.Kodeord` went with the
  `SiteLog` table (migration `DropSiteLog`).
- **Mail.** `IMailService` is new in Core; the registered implementation is `NoMailService`, which only
  logs. `ForgotPassword`/`ResetPassword` exist and work, but the login page links to them only once
  `IMailService.IsConfigured` is true.
- **Login name.** The Local login accepts the member number as well as `Username` and `Email`, so a configured
  `SuperAdmin` can log in before anyone has given the row a username or mail.
- **Password rules** take the club name from `Auth:ClubName`.
- **OIDC e-mail verification.** `email_verified` is honoured when present; Entra ID and Google issuers are
  trusted without it; `Auth:Oidc:TrustEmail` does the same for another IdP. The IdP's role claim type is
  mapped to an unused name so `User.IsInRole` only ever sees Logbogen's own role.
- **Cookie security.** `Secure` is `Always` except in the Development environment, where the launch profile
  is plain `http://localhost`.
- **Console command.** `dotnet run --project Logbogen -- --set-password <memberNumber>` prompts for a
  password and exits without starting the web host.
- **Administrators page.** An administrator cannot revoke their own `Admin` row; a `SuperAdmin` can remove a
  redundant row for themselves.
- **AccessDenied** moved to `Pages/Account`; `/Logbog/AccessDenied` and `/Logbook/AccessDenied` still route to it.
- **Tests.** `Logbogen.Tests/Auth` covers role resolution, policies, Local sign-in and lockout, reset tokens,
  the bootstrap and legacy-password jobs, OIDC claim mapping, cookie revalidation, the host's redirect
  rules through `WebApplicationFactory`, and the kiosk allow-list for API write actions. The OIDC round trip
  itself is not covered; the manual checklist against a Keycloak container is still to be written.
- **Third scheme.** Besides the cookie (and OIDC when configured) there is now the `ApiKey` scheme for the
  statistics API (section 5.3, `Docs/StatisticsApi.md`). It is only consulted by the `StatisticsApi` policy;
  the default scheme stays the cookie. The kiosk controllers moved to `Controllers/Client`, the statistics
  controller lives in `Controllers/Statistics`.
- **Log.** `SystemLog` replaced `SiteLog` in December 2026; where the sections above say `SiteLog`, read `SystemLog`.
- **SystemLog viewer** is implemented at `/Admin/Site/Log` (not `/Admin/System`: a `System` folder would put a
  `...Pages.Admin.System` namespace in scope and shadow `System` in the other admin pages). It is read-only,
  newest first, filterable by event and free text. The menu entry
  is only rendered for a `SuperAdmin`.
