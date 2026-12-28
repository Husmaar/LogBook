# LogBook

Danish rowing/kayak club logbook (ASP.NET Core Razor Pages, .NET 11, EF Core). Two faces: a kiosk
client at `/Client` for registering trips, and a login-protected admin area under `/Admin` for
members, boats, boat types, difficulties, destinations and reservations. Philosophy (see README): easy to use, hard to
make mistakes, no features that are not indispensable.

## UI

- Use /logbook-design when adding new UI elements (skill lives in `.claude/skills/logbook-design`).
- All UI copy is Danish. Strings go in `LogBook.Client/Resources/SharedResource.resx` (default) and
  `SharedResource.da.resx`; UI culture is `da-DK`.
- New identifiers (tables, columns, enums, settings, resource keys) are English. Tables already have English
  names (`Rowers`, `Boats`, ...; mapping in `Docs/DB.md`), and so do the `Rowers`, `Trips`, `Destinations`, `BoatReservations`, `BoatCategories`, `BoatTypes`,
  `BoatDifficulties`, `TripParticipants`, `Boats`, `PermissionTypes` and `Permissions` columns and properties and the C# entity classes. Danish columns in
  the other tables and Danish C# property names (`Medlemsnr`) stay until they are renamed too.

## Solution layout

| Project | Role |
|---|---|
| `LogBook.Client` | Web app. Pages (`Account`, `Admin`, `Logbook`, `Shared`), `Infrastructure`, `Resources`, `TypeScript`, `wwwroot` |
| `LogBook.Core` | EF Core `LogBookContext`, migrations, models, services, `Auth`, `Import`, `Logging` (the `SystemLog` ILogger provider), validation |
| `LogBook.API` | `Controllers/Client` (kiosk API, anonymous, routes kept for the TypeScript client), `Controllers/Statistics` (statistics API for the club website, `X-Api-Key`), models, logbook websocket (`Socket/`), `StatisticsApi.http` sample calls |
| `LogBook.Tests` | xUnit; `Auth`, `Import`, `Logging` and `Statistics` tests, SQLite in-memory and `WebApplicationFactory` |

Admin pages derive from `AdminPageModel`; the `/Admin` folder is protected by policy in `Program.cs`.

## Commands

Run from the repo root unless noted.

```bash
dotnet build LogBook.slnx
dotnet test LogBook.Tests
npm run build:ts --prefix LogBook.Client        # compile TypeScript in LogBook.Client/TypeScript to wwwroot/Frontend/Scripts
dotnet ef database update --project ./LogBook.Core --startup-project ./LogBook.Client
dotnet ef migrations add <Name> --project ./LogBook.Core --startup-project ./LogBook.Client
```

(`Docs/DB.md` still uses the old `Logbogen.*` project names in its commands; use the ones above.)

## Running and previewing

- `.claude/launch.json` starts the server with `dotnet run --no-build` on http://localhost:60441. It does
  not build, so **build first**, and stop the server before rebuilding (it locks the dll).
- The admin area needs a login. On the dev database the SuperAdmin is member `985814` (member number is
  the login name). Set or reset its password from `LogBook.Client/`:
  `dotnet bin/net11.0/LogBook.Client.dll --set-password 985814` (stop the dev server first).
- Never put real passwords or API keys in chat, commits or docs. Local config secrets
  (`Auth:Local:BootstrapPassword`, `Auth:Oidc:ClientSecret`, `Import:Conventus:Key`, `Mail:Smtp:Password`) stay out of git.

## Configuration (`LogBook.Client/appsettings.json`)

Behaviour is chosen by config, not code: `Database:Provider` (SqlServer by default, MySQL package
present), `Auth:Provider` (`Local` or OIDC SSO), `Auth:SuperAdmins` (member numbers; always admin),
`Features:Admin:Menu:Members` (false hides Medlemmer in the admin menu), `Import:Source` (Conventus). `Import:ProtectedMemberNumbers` are never touched by the import.
`StatisticsApi:ApiKeys` (secret, empty in git; the dev settings file holds a dev key) and
`StatisticsApi:CacheSeconds` configure the statistics API.

## Docs

- `Docs/Configuration.md`: settings, secrets and the CSV import format. `Docs/Technical.md`: solution layout and build.
- `Docs/Concepts/Authorization.md`: auth design (cookie auth, `SuperAdmin`/`Admin` roles, Local vs SSO).
  Implemented; section 13 lists where code departs from the text.
- `Docs/Concepts/Import_architecture.md`: member import design.
- `Docs/Concepts/Logging.md`: `ILogger` and the `SystemLog` table, and what must never be logged.
- `Docs/StatisticsApi.md`: the statistics API endpoints, key handling and the km definitions.
- `Docs/DB.md`: database and EF tooling. `Docs/TestDatabaseData.sql`: test data.
- Update the relevant concept doc when a change departs from it.
