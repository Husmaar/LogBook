# Technical overview

LogBook is built with ASP.NET Core Razor Pages on .NET 11 and Entity Framework Core. The kiosk client is written in
TypeScript. The user interface is Danish (`da-DK`) by default and can be switched to English (`en-US`) for the whole
site; see [Configuration.md](Configuration.md).

## Solution layout

| Project | Role |
|---|---|
| `LogBook.Client` | Web app: pages, infrastructure, resources, TypeScript and static files |
| `LogBook.Core` | EF Core context and migrations, models, services, authentication, import, logging, statistics and validation |
| `LogBook.API` | Controllers for the kiosk and the statistics API, models and the logbook websocket |
| `LogBook.Tests` | xUnit tests for authentication, import, logging and statistics |

Everything is served by one web app, `LogBook.Client`:

| Path | What it serves | Access |
|---|---|---|
| `/Client` | Kiosk client; `/` redirects here | Anonymous |
| `/api/...` | Data for the kiosk: boats, boat types, destinations and members | Anonymous |
| `/ws/logbog` | Websocket that creates, finishes and deletes trips, and sends the trips in progress to every open kiosk | Anonymous |
| `/Admin` | Administration | Login |
| `/api/statistics/...` | Read-only statistics for the club's website | API key |

Because the kiosk is anonymous, access to the site should be restricted, for example to the club's IP address. See
[GettingStarted.md](GettingStarted.md).

## Build and test

Run from the repository root:

```powershell
npm install --prefix LogBook.Client
npm run build:ts --prefix LogBook.Client
dotnet build LogBook.slnx
dotnet test LogBook.Tests
```

The compiled scripts are not in Git, so the kiosk does not respond until `build:ts` has run.
[GettingStarted.md](GettingStarted.md) covers the database, the first login and deployment.
