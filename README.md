# LogBook

A web-based logbook for rowing and kayak clubs, used to keep track of which boats are on the water and who is in them. It has two parts: a kiosk client for registering trips, and an admin area for managing members, boats, boat types, destinations and reservations.

## Philosophy

LogBook is built on the idea that it should be easy to use and hard to make mistakes. That means features are not added because they can be, but because they are indispensable.

## Client

The client lives at the site root and is intended to run as a kiosk at the club. Members use it to register trips: which boat goes out, with whom, and where to. Trips are kept in sync through a logbook websocket.

## Administration

The admin area lives under `/Admin` and requires a login. It is used to manage:

- Members
- Boats and boat types
- Destinations
- Reservations

Members can be imported from Conventus. Access is controlled by two roles, `Admin` and `SuperAdmin`; see [Docs/Concepts/Authorization.md](Docs/Concepts/Authorization.md).

## Technical

Built with ASP.NET Core Razor Pages on .NET 11 and Entity Framework Core. All UI text is Danish (`da-DK`).

### Solution layout

| Project | Role |
|---|---|
| `LogBook.Client` | Web app (assembly `LogBook.Client`): pages, infrastructure, resources, TypeScript and static files |
| `LogBook.Core` | EF Core context and migrations, models, services, authentication, import and validation |
| `LogBook.API` | Controllers, models and the logbook websocket |
| `LogBook.Tests` | xUnit tests for authentication and import |

### Configuration

Behaviour is chosen in `LogBook/appsettings.json`, not in code:

| Setting | Purpose |
|---|---|
| `Database:Provider` | `SqlServer` (default) or `MySQL` |
| `Auth:Provider` | `Local` login or OIDC single sign-on |
| `Auth:SuperAdmins` | Member numbers that are always administrators |
| `Import:Source` | Member import source (Conventus) |
| `Import:ProtectedMemberNumbers` | Member numbers the import never touches |

Secrets (`Auth:Local:BootstrapPassword`, `Auth:Oidc:ClientSecret`, `Import:Conventus:Key`) must be kept out of version control.

### Documentation

- [Docs/GettingStarted.md](Docs/GettingStarted.md): build, run and set up a local admin login
- [Docs/Concepts/Authorization.md](Docs/Concepts/Authorization.md): authentication and authorization design
- [Docs/Concepts/Import_architecture.md](Docs/Concepts/Import_architecture.md): member import design
- [Docs/DB.md](Docs/DB.md): database and EF tooling
- [Docs/TestDatabaseData.sql](Docs/TestDatabaseData.sql): test data
