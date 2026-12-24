# Configuration

LogBook's behaviour is chosen by configuration, not in code. The defaults live in
[`LogBook.Client/appsettings.json`](../LogBook.Client/appsettings.json).

## Where settings are read from

Later sources override earlier ones:

1. `appsettings.json`: shared defaults, committed to Git. Never put secrets here.
2. `appsettings.{Environment}.json`: `appsettings.Development.json` on a developer machine,
   `appsettings.Production.json` on the server.
3. Environment variables. Write `:` as `__`, for example `Database__Provider`.

[GettingStarted.md](GettingStarted.md) has complete examples for development and production.

### Secrets

Keep these out of version control:

- `ConnectionStrings:LogBook`, when it holds a password
- `Auth:Local:BootstrapPassword`
- `Auth:Oidc:ClientSecret`
- `Import:Conventus:Key`
- `StatisticsApi:ApiKeys`

Git ignores `appsettings.Development.json`, but **not** `appsettings.Production.json`. Create the production file
in the publish folder or on the server, not in the repository.

## Site and database

| Setting | Purpose |
|---|---|
| `Database:Provider` | `SqlServer` or `MySql`. The committed file says `MySql`, but the setup guide for new databases only covers SQL Server, so set `SqlServer` for a new installation. |
| `ConnectionStrings:LogBook` | Connection string for the chosen provider |
| `AppSettings:ApiBaseUrl` | Base URL the kiosk fetches its data from, normally `/api`. Not in the committed file, and the kiosk needs it. |
| `AppSettings:LogbogSocketUrl` | The kiosk's websocket address, ending in `/ws/logbog`. Use `wss://` on an HTTPS site. |
| `Localization:UICulture` | Language of the whole site: `da-DK` (default) or `en-US` |
| `Admin:ShowMembersMenu` | `false` hides the members entry in the admin menu, for clubs that maintain members through the import |

## Login

See [Concepts/Authorization.md](Concepts/Authorization.md) for the design.

| Setting | Purpose |
|---|---|
| `Auth:Provider` | `Local` (member number and password) or `Oidc` (single sign-on) |
| `Auth:SuperAdmins` | Member numbers that are always administrators |
| `Auth:SessionHours` | How long an admin login lasts (sliding) |
| `Auth:RevalidateMinutes` | How often the role of a signed-in administrator is checked again |
| `Auth:ClubName` | The club's name, which passwords may not contain |
| `Auth:Local:MaxFailedAttempts`, `Auth:Local:LockoutMinutes` | When an account is locked, and for how long |
| `Auth:Local:BootstrapPassword` | First password for SuperAdmins that have none. Remove it after the first login. |
| `Auth:Oidc:*` | Identity provider settings, used when `Auth:Provider` is `Oidc` |

## Member import

One source is active per installation. See [Concepts/Import_architecture.md](Concepts/Import_architecture.md) for
the design.

| Setting | Purpose |
|---|---|
| `Import:Source` | `Conventus`, `Csv` or `None` |
| `Import:ProtectedMemberNumbers` | Member numbers the import never touches |
| `Import:MarkMissingAsResigned` | Propose members that came from this source, but are no longer in it, as resigned (default `true`) |
| `Import:PermissionMode` | `AddOnly` only adds permissions; `Mirror` also removes those the source no longer grants |
| `Import:Conventus:Forening`, `Import:Conventus:Key` | The club's Conventus id and API key |

### CSV files

Set `Import:Source` to `Csv` to import members from an uploaded `.csv` file. The first row must hold the column names.
With the default settings a file looks like this:

```csv
Medlemsnr;Fornavn;Efternavn;Mail;Foedselsdag;Status;Grupper;EPPLicensNummer
1001;Anders;Nielsen;anders@example.dk;1980-05-17;Aktiv;;
1002;Birgitte;Hansen;;24-07-1972;Passiv;;
```

| Setting | Purpose |
|---|---|
| `Import:Csv:Delimiter` | Field separator: `;` (default), `,` or `tab` |
| `Import:Csv:Columns` | The column name in the file for each field, so the club's own export can be used as it is |
| `Import:Csv:StatusValues` | Translates the file's status values to `Medlem`, `Passiv` or `Udmeldt` |
| `Import:Csv:DateFormat` | Birthday format, if it is not one of the common ones such as `1980-05-17` or `17-05-1980` |

- `ExternalId`, `FirstName` and `LastName` must be mapped to a column. Set any other field to `""` if the file has
  no such column; a configured column that is missing from the file stops the import.
- Columns that are not mapped are ignored.
- Files saved as UTF-8 or by Danish Excel (Windows-1252) both work.
- Upload the full member list. With `MarkMissingAsResigned` on, members from an earlier CSV import that are missing
  from the file are proposed as resigned.

## Statistics API

See [StatisticsApi.md](StatisticsApi.md).

| Setting | Purpose |
|---|---|
| `StatisticsApi:ApiKeys` | Accepted API keys. Empty means every request is rejected. |
| `StatisticsApi:CacheSeconds` | How long an answer is cached; `0` disables caching |

## Logging

`Logging:SystemLog:LogLevel` decides what is written to the system log in the database. See
[Concepts/Logging.md](Concepts/Logging.md).
