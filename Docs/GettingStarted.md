# Getting started

This guide takes you from nothing to a logbook running in your club. It has two tracks:

- **Part A: try LogBook on your own computer.** Start here, even if your goal is a web host. You get to know
  the parts, and mistakes are free.
- **Part B: put LogBook into production on a web host.** Requires Windows hosting with .NET. Read
  [Choose a web host](#1-choose-a-web-host) **before** you buy anything.

You need to be able to open a terminal and paste commands into it. You do not need to know how to program.
If you would like help along the way, [let an AI assistant guide you](GettingStartedUsingAI.md).

The LogBook user interface is in Danish. Menu names are therefore given in Danish, with the English meaning in
parentheses.

## Overview: what is LogBook made of?

```
 Boathouse kiosk ────┐
   (browser)         │  HTTPS + WebSocket   ┌──────────────┐        ┌────────────┐
                     ├─────────────────────►│   LogBook    │───────►│ SQL Server │
 Administrator ──────┘                      │  (.NET app)  │        │ (database) │
   (browser, /Admin)                        └──────────────┘        └────────────┘
```

| Part | What it does |
|---|---|
| **The kiosk** (`/Client`) | The screen members use to register trips. No login required. |
| **The admin area** (`/Admin`) | Members, boats, destinations and reservations. Login required. |
| **The database** | Holds all the data. This is what you need to back up. |

Terms you will meet along the way:

| Term | Meaning |
|---|---|
| **.NET** | The Microsoft platform LogBook is written for. LogBook uses version 11. |
| **SDK / runtime** | The *SDK* builds the program (your computer). The *runtime* runs the finished program (the web host). |
| **IIS** | The web server in Windows, used by Windows web hosts. |
| **WebSocket** | An open connection that keeps the kiosk's list of trips in progress up to date. |
| **Connection string** | A line of text that tells LogBook where the database is and how to log in to it. |
| **Publish** | To collect the finished program in one folder that can be copied to the web host. |

---

# Part A: Try LogBook on your own computer

The commands are written for PowerShell on Windows and are run from the project's root folder unless stated
otherwise.

## 1. Install the tools

| Tool | Used for | Check in the terminal |
|---|---|---|
| [.NET 11 SDK](https://dotnet.microsoft.com/download) | Building and running LogBook | `dotnet --list-sdks` shows a line starting with `11.` |
| [Node.js](https://nodejs.org/) (LTS) | Compiling the kiosk's TypeScript | `node -v` |
| [Git](https://git-scm.com/) | Downloading the code | `git --version` |
| [SQL Server Express or Developer](https://www.microsoft.com/sql-server/sql-server-downloads) | The database (both are free) | |
| [SQL Server Management Studio](https://learn.microsoft.com/ssms/) (SSMS) | Viewing and editing the database | |

Finally, install the tool that creates the database tables:

```powershell
dotnet tool install --global dotnet-ef --version "10.*"
```

Version 10 is correct even though LogBook uses .NET 11: the database packages are still on version 10
(see [DB.md](DB.md)).

## 2. Download and build the code

```powershell
git clone https://github.com/Husmaar/LogBook.git
cd LogBook
npm install --prefix LogBook.Client
npm run build:ts --prefix LogBook.Client
dotnet build LogBook.slnx
```

`build:ts` is easy to forget. The compiled scripts are not in Git, and without them the kiosk opens as a page
that does not respond.

**Check:** The last command finishes without errors (`0 Error(s)`). Warnings do not stop the build.

## 3. Create your local configuration

Settings are read from several places, and the last one wins:

1. `appsettings.json`: shared defaults. It is in Git, so it must **never** contain passwords.
2. `appsettings.Development.json` on your computer, or `appsettings.Production.json` on the web host.
3. Environment variables. `:` is written as `__`, for example `Database__Provider`.

Create `LogBook.Client/appsettings.Development.json` (Git ignores the file):

```json
{
  "Database": { "Provider": "SqlServer" },
  "ConnectionStrings": {
    "LogBook": "Server=localhost\\SQLEXPRESS;Database=LogBook;Integrated Security=True;TrustServerCertificate=True"
  },
  "AppSettings": {
    "ApiBaseUrl": "/api",
    "LogbogSocketUrl": "ws://localhost:60441/ws/logbog"
  },
  "Auth": {
    "SuperAdmins": [ 1001 ]
  }
}
```

- `Server` must match your SQL Server. `localhost\SQLEXPRESS` is the default for Express. In JSON, `\` is
  written as `\\`.
- `SuperAdmins` lists member numbers that are always administrators. 1001 is a member from the test data in the
  next step.

## 4. Create the database

```powershell
dotnet ef database update --project ./LogBook.Core --startup-project ./LogBook.Client
```

The command creates the database and its tables, which are empty. Then open
[`Docs/TestDatabaseData.sql`](TestDatabaseData.sql) in SSMS, select the `LogBook` database at the top, and run
the file (F5). It creates boat types, destinations and a number of fictitious members.

Then run this in the same database:

```sql
SET IDENTITY_INSERT Destinations ON;
INSERT INTO Destinations (DestinationId, Name, DistanceKm) VALUES (-1, N'Ukendt', 0), (-2, N'Anden destination', 0);
SET IDENTITY_INSERT Destinations OFF;
```

LogBook uses these two rows itself: `-2` ("other destination") is a destination the member types in freely, and
`-1` ("unknown") is the default value. If `-2` is missing, trips with a typed-in destination cannot be saved.

## 5. Set a password for the administrator

```powershell
dotnet run --no-build --project LogBook.Client -- --set-password 1001
```

Type a password of at least 12 characters. It must not contain the member's name or the club's name. The
characters are not shown as you type. **Check:** It says `Password set.`

## 6. Start LogBook

```powershell
dotnet run --no-build --project LogBook.Client
```

| Address | What you should see |
|---|---|
| http://localhost:60441/Client | The kiosk |
| http://localhost:60441/Admin | Login. Use the member number `1001` and your password. |

The test data contains no boats. Create one under **Bådliste** (boats) with any member as the owner, and then
try registering a trip in the kiosk.
Stop LogBook with `Ctrl+C`; you also need to do this before building again.

To run the automated tests: `dotnet test LogBook.Tests`.

---

# Part B: Put LogBook into production on a web host

## 1. Choose a web host

**An ordinary web hosting plan is rarely enough.** Most cheap plans run Linux and are made for PHP and
WordPress. They can serve files and run PHP, but not a .NET program such as LogBook. You need
**Windows hosting with ASP.NET Core**.

| Requirement | Why |
|---|---|
| **Windows with IIS and ASP.NET Core** | Runs the program itself. "ASP.NET 4.x" alone is the old version and is **not** enough. |
| **.NET 11** | LogBook is built for .NET 11. Otherwise the provider must allow *self-contained* programs, see below. |
| **SQL Server (MSSQL)** | The database. A few hundred MB is a good starting point for a club. |
| **WebSocket** | Without it, the kiosk can neither save trips nor show who is on the water. |
| **HTTPS certificate** | Outside the development environment, admin login only works over HTTPS. |
| **FTPS or Web Deploy** | For uploading the files. |
| **Database backup** | Ask how often it is taken and how you get data back. |

LogBook can be configured for MySQL, but the instructions for new databases only work with SQL Server. Choose
MSSQL.

### Ask the provider before you buy

> Hello. We want to run an ASP.NET Core application on .NET 11 on a Windows hosting plan.
>
> 1. Is the ASP.NET Core 11 Hosting Bundle installed? If not, may we run a self-contained application?
> 2. Is WebSocket Protocol enabled in IIS?
> 3. Is an MSSQL database included, and can we connect to it externally with SQL Server Management Studio?
> 4. Is an HTTPS certificate included?
> 5. How often is the database backed up, and how do we restore it?
> 6. Can we restrict access to the site by IP address?

### Which type of hosting?

| Type | Advantages | Disadvantages | Suited to |
|---|---|---|---|
| **Windows web hosting** | The provider maintains the server. Predictable fixed price. | You depend on the provider's .NET version. | **Most clubs** |
| **Azure App Service + Azure SQL** | Microsoft's own platform. | More to set up, and the price follows usage. | Clubs with someone skilled in IT |
| **Windows server (VPS)** | Full control. | You handle updates, security and backup yourself. | Only if you have someone who will maintain it |
| **PC at the club** | No monthly cost. | Power cuts, theft and backup are your own problem. | Testing |

.NET can also run on Linux, but this has not been tested with LogBook and is not described here.

In Denmark, [aspnethotel.dk](https://www.aspnethotel.dk/) and [ScanNet](https://www.scannet.dk/webhotel/), among
others, sell Windows hosting with ASP.NET Core and MSSQL. When their pages were read in December 2026, neither
mentioned .NET 11, and only aspnethotel.dk mentioned WebSocket. They are examples, not recommendations, so ask
the questions above.

### If the web host does not have .NET 11

You can then upload .NET together with the program. This is called *self-contained* and takes up more space. The
web host must still have IIS with the ASP.NET Core module and allow the program to start. With this solution, it
is up to you to publish again to get security updates for .NET.

Microsoft supports .NET 11 until **14 November 2028**
([overview](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)). LogBook must be upgraded before
then.

## 2. Create the database

1. Create an MSSQL database in the web host's control panel. Note the server, database name, username and
   password.
2. Generate a script with all the tables on your own computer:

   ```powershell
   dotnet ef migrations script --idempotent --project ./LogBook.Core --startup-project ./LogBook.Client -o schema.sql
   ```

3. Connect to the database with SSMS (or the provider's tool), select the right database, and run `schema.sql`.
   *Idempotent* means that the script skips whatever has already been done.
4. Create the system destinations and yourself as the first member. Change the number, name and e-mail:

   ```sql
   SET IDENTITY_INSERT Destinations ON;
   INSERT INTO Destinations (DestinationId, Name, DistanceKm) VALUES (-1, N'Ukendt', 0), (-2, N'Anden destination', 0);
   SET IDENTITY_INSERT Destinations OFF;

   INSERT INTO Rowers (MemberNumber, FirstName, LastName, Email, CreatedAt, UpdatedAt)
   VALUES (1234, N'FirstName', N'LastName', N'mail@example.dk', GETDATE(), GETDATE());
   ```

   Use your real member number from the club's member system, so that a later import recognises you.

5. Create basic data, not all of which can be created in the admin area. A **difficulty** is optional
   for a boat and belongs to a boat type:

   ```sql
   INSERT INTO BoatCategories (BoatCategoryId, Title) VALUES (1, N'Ikke angivet');
   INSERT INTO BoatTypes (BoatTypeId, Title, BoatCategoryId, SortOrder) VALUES (1, N'Ukendt', 1, 0);
   INSERT INTO BoatDifficulties (DifficultyId, Title, BoatTypeId) VALUES (1, N'1 - Let', 1);

   SET IDENTITY_INSERT PermissionTypes ON;
   INSERT INTO PermissionTypes (PermissionTypeId, Name) VALUES (1, N'Korttursstyrmand'), (2, N'Langtursstyrmand');
   SET IDENTITY_INSERT PermissionTypes OFF;
   ```

   The names are in Danish because they are shown in the user interface (*Ikke angivet*: not specified, *Ukendt*:
   unknown, *Let*: easy, *Korttursstyrmand* and *Langtursstyrmand*: coxswain for short and long trips). The kiosk treats
   members with permission type `1` or `2` as coxswains. Add more permissions in the same way; more
   difficulties can be added under **Sværhedsgrader** in the admin area.

> Do **not** run `TestDatabaseData.sql` here. It creates fictitious members with a known password.

## 3. Publish the program

On your own computer:

```powershell
npm run build:ts --prefix LogBook.Client
dotnet publish LogBook.Client -c Release -o C:\LogBookPublish
```

If the web host does not have .NET 11, use this as the last line instead:

```powershell
dotnet publish LogBook.Client -c Release -r win-x64 --self-contained -o C:\LogBookPublish
```

> **Important:** Delete `appsettings.Development.json` from `C:\LogBookPublish` before you upload anything.
> `dotnet publish` includes the file, and it may contain your local passwords.

**Check:** The folder contains `LogBook.Client.dll`, `web.config` and
`wwwroot\Frontend\Scripts\dk`. If `dk` is missing, `build:ts` has not been run.

## 4. Create the production configuration

Create `appsettings.Production.json` in `C:\LogBookPublish`. Replace the domain, database details, member number
and club name:

```json
{
  "Database": { "Provider": "SqlServer" },
  "ConnectionStrings": {
    "LogBook": "Server=SERVER;Database=DATABASE;User ID=USERNAME;Password=PASSWORD;Encrypt=True"
  },
  "AppSettings": {
    "ApiBaseUrl": "/api",
    "LogbogSocketUrl": "wss://logbook.yourdomain.dk/ws/logbog"
  },
  "Auth": {
    "ClubName": "Your club's name",
    "SuperAdmins": [ 1234 ],
    "Local": { "BootstrapPassword": "A-LONG-TEMPORARY-PASSWORD" }
  },
  "Import": {
    "Source": "None",
    "ProtectedMemberNumbers": [ 1234 ]
  }
}
```

- `Database:Provider` must be included, because `appsettings.json` otherwise selects MySQL.
- `ApiBaseUrl` and `LogbogSocketUrl` must be included, otherwise the kiosk cannot fetch data. The socket address
  must start with `wss://` (the encrypted version of `ws://`) and end with `/ws/logbog`.
- `BootstrapPassword` gives the administrator a first password when LogBook starts. You remove it again in
  step 6.
- If you get a certificate error from the database, ask the provider for the right connection string.
  `TrustServerCertificate=True` makes the error go away, but then nothing verifies that it is the right server.

> The file contains secrets. Never put it in Git, and do not send it by e-mail. Keep the passwords in the club's
> password manager.

## 5. Upload the files

1. Enable HTTPS for the domain in the control panel.
2. Select .NET Core / "No Managed Code" for the site if the control panel asks.
3. Copy the **contents** of `C:\LogBookPublish` to the site's root folder with FTPS or Web Deploy. `web.config`
   must be directly in the root.
4. Restart the site (*application pool*).

## 6. First login

1. Open `https://logbook.yourdomain.dk/Admin` and log in with your member number and the temporary password.
2. Open yourself under **Medlemmer** (members) and change the password.
3. Remove `BootstrapPassword` from `appsettings.Production.json` on the web host, and restart the site.

The "forgot password" function needs an SMTP server; see *Mail* in [Configuration.md](Configuration.md). Without it, an
administrator sets a new password under **Medlemmer**. If nobody can log in, and the database allows external access, you can do it from your own
computer:

```powershell
$env:ConnectionStrings__LogBook = "<connection string for the production database>"
dotnet run --no-build --project LogBook.Client -- --set-password 1234
Remove-Item Env:ConnectionStrings__LogBook
```

## 7. Enter the club's data

Follow the order, since later steps use the earlier ones:

1. **Bådkategorier** (boat categories), for example kayak and inrigger.
2. **Bådtyper** (boat types), for example sea kayak. Each type belongs to a category.
   **Sværhedsgrader** (difficulty levels) are optional and belong to a boat type.
3. **Destinationer** (destinations) with the distance in km.
4. **Medlemmer** (members): create them by hand or import them. Set `Import:Source` to `Conventus` (requires an
   association number and API key) or `Csv`. See [Import_architecture.md](Concepts/Import_architecture.md).
5. **Bådliste** (boats): the club's boats. Every boat must have an owner, so create a member with the club's name
   for the club's own boats. Leave the difficulty at *– ingen –* (none) if you do not use difficulties.
6. **Administratorer** (administrators): give the right people access.

If you want to log in with Microsoft 365 or similar, see [Authorization.md](Concepts/Authorization.md).

## 8. Protect the members' data

**The kiosk does not require a login.** Anyone who can open the address can see the members' names and create,
finish and delete trips. This is deliberate, because it has to be easy in the boathouse, but it means the site
should not be open to the whole world:

- Restrict access to the club's static IP address on the web host. If you want to use `/Admin` from home, those
  addresses must be allowed too. A secret domain name is not protection.
- Member data is personal data. Get a data processing agreement with the provider, and settle GDPR matters with
  the board.

## 9. Set up the kiosk

Use a PC or tablet in the boathouse with an up-to-date browser. With Edge on Windows, you can start in full
screen:

```powershell
Start-Process msedge "--kiosk https://logbook.yourdomain.dk/Client --edge-kiosk-type=fullscreen"
```

Close it with `Alt+F4`. Give the kiosk its own Windows user without administrator rights.

**Final test:** Create a trip in the kiosk, see that it is also shown as in progress on another screen, and
finish it again.

---

# Operation

## Update to a new version

1. Back up the database.
2. Get the code with `git pull`, and publish as in [Part B, step 3](#3-publish-the-program). Remember to delete
   `appsettings.Development.json`.
3. Stop the site, since the files may otherwise be locked.
4. Generate and run `schema.sql` again, as in [Part B, step 2](#2-create-the-database) (items 2 and 3 only).
5. Upload the files, but **keep** `appsettings.Production.json` on the web host.
6. Start the site, and repeat the final test.

## Backup

A backup is not a backup until you have tried restoring it. Do so once before the season starts. Also keep a
secure copy of `appsettings.Production.json`.

# Troubleshooting

| Symptom | Likely cause |
|---|---|
| **HTTP 500.19** | The ASP.NET Core module is missing on the web host. Contact the provider. |
| **HTTP 500.30 / 500.31** | The program cannot start, or .NET 11 is missing. See the log (below). |
| **File listing or HTTP 403** | `web.config` is not in the root, or the web host does not run ASP.NET Core. |
| **The kiosk is shown but does not respond** | `build:ts` was not run before publishing. |
| **The kiosk has no boats or members** | `ApiBaseUrl` is missing, or the database cannot be reached. |
| **Trips are not saved** | WebSocket is disabled, or `LogbogSocketUrl` is wrong. Press F12 and look for errors under *Console*. |
| **Only trips with a typed-in destination fail** | Destination `-2` is missing from the database. |
| **Login fails without saying why** | Is the member number in `SuperAdmins`, and does the member exist? Are you using HTTPS? After 5 failed attempts the account is locked for 15 minutes. |
| **`Unsupported database provider`** | `Database:Provider` must be `SqlServer`. |
| **`Member ... does not exist`** | The member has not been created, or you are connected to the wrong database. |
| **The build fails because a file is in use** | LogBook is still running. Stop it with `Ctrl+C`. |

**Log for startup errors:** Create a folder `logs` next to `web.config`, change `stdoutLogEnabled` to `"true"` in
`web.config`, and restart. The error is now in a file in `logs`. Turn it off again afterwards, because the file
keeps growing.

**Once LogBook is running**, a SuperAdmin can see events under **Systemlog** (system log) in the admin area.

# Read more

- [DB.md](DB.md): the database and migrations
- [Authorization.md](Concepts/Authorization.md): login, roles and single sign-on
- [Import_architecture.md](Concepts/Import_architecture.md): importing members
- [Logging.md](Concepts/Logging.md): what is logged
- [StatisticsApi.md](StatisticsApi.md): show the club's statistics on its website
