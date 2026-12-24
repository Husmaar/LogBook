# Member import architecture

## Abstract

Logbogen keeps its own copy of the club's members in the `Rowers` table, but the authoritative
member list lives in the club's member system (Conventus today, possibly something else for another
club). This document describes how the admin area imports that list. One source is active per
installation, selected by configuration, and each source is a small adapter that converts the
system's data (REST API or an uploaded file) into a canonical member record. Everything after
that point is shared: a pipeline matches the incoming members against the database by an external id
or member number, computes a plan of creates, updates and resignations, shows the plan to the
administrator on a preview page, and applies the confirmed changes in one transaction with an audit
trail in the SystemLog. The import only writes the columns it owns (names, mail, birthday, status,
licence number, group-based permissions) and never deletes a member, so it can be run repeatedly
without disturbing local data such as passwords, privacy settings and admin comments. The pipeline,
the Conventus and CSV adapters, the admin page and the xUnit tests are implemented; scheduled
synchronisation is planned.

## Introduction

How the admin area imports member data from the club's member system into Logbogen.

The admin area is `Logbogen.Client/Pages/Admin` (Razor Pages on top of `AdminPageModel`). There is no
separate admin project; "Admin.Logbogen" in this document means that folder. The *Importér* button on
the Members list opens the import page described in section 11.

## 1. Goals

- An administrator can pull the club's members from an external member system and get them created,
  updated or marked as resigned in the `Rowers` table, with a preview before anything is written.
- Group memberships in the source (e.g. "Frigivet i inrigger") can be turned into rows in `Permissions`.
- Exactly **one source is active per installation**, chosen by configuration. Supporting a new system
  means writing one adapter class; the pipeline, the database rules and the admin page do not change.
- Sources are typically REST APIs, but a file upload (CSV) must fit the same contract, because every
  member system can export a CSV and that is the cheapest way to get a club started.
- Imports are repeatable: running the same import twice produces no changes the second time.

Non-goals (for now): writing data back to the source, importing trips, boats or reservations, and
real-time synchronisation. The design leaves room for a scheduled sync later (section 13).

## 2. Where the code lives

| Location | Content |
|---|---|
| `Logbogen.Core/Import/` | Contracts (`IMemberImportSource`, `IMemberImportService`), the canonical `ImportedMember`, the plan types, `ImportOptions`, `ImportLock`, `MemberImportService` (the pipeline), `NoMemberImportSource` and the DI extension. No UI, no source-specific code. |
| `Logbogen.Core/Import/Sources/Conventus/` | The Conventus adapter: `ConventusOptions`, `ConventusClient` (typed HttpClient) and `ConventusMemberImportSource`. Further adapters get a sibling folder; one that needs heavy packages can be moved to its own class library because it only implements interfaces from Core. |
| `Logbogen.Core/Import/Sources/Csv/` | The CSV adapter: `CsvOptions` (delimiter, column names, status values) and `CsvMemberImportSource`, which reads the uploaded file (section 9.2). |
| `Logbogen.Core/Validation/MemberValidation.cs` | Required/length rules for `Rowers`, shared by the admin pages (`MemberRules`) and the import. |
| `Logbogen.Core/Enums/LogStatusKoder.cs` | Event codes 30–32 for the SystemLog (section 7). |
| `LogBook.Core/Migrations/20260406090130_InitialCreate.cs` | Has the two new `Rowers` columns (section 10). |
| `Logbogen.Client/Pages/Admin/Members/Import.cshtml(.cs)` | The import page: preview and apply. |
| `Logbogen.Client/Program.cs` | `builder.Services.AddMemberImport(builder.Configuration)`. |
| `Logbogen.Client/appsettings*.json` | The `Import` section (section 8). Secrets go in user-secrets or environment variables. |
| `Logbogen.Client/Resources/SharedResource*.resx` | Texts for the import page (keys `Import*`, `ImportReason_*`, `ExternalSource`, `ExternalId`), Danish and English. |
| `Logbogen.Tests/Import/` | xUnit tests for the pipeline (SQLite in-memory) and both adapters, with the recorded fixtures under `Fixtures/` (section 12). |

Core already holds the EF model, `ILogbookService`, so the pipeline has everything it
needs there. Keeping it in Core also means a future console tool or background job can run an import
without the web host.

## 3. Overview

```mermaid
flowchart LR
    S[(Member system<br/>REST API or file)] --> A[Adapter<br/>IMemberImportSource]
    A --> B[ImportBatch<br/>canonical members + groups]
    B --> D[Matcher + differ<br/>MemberImportService.PreviewAsync]
    DB[(Rowers<br/>Permissions<br/>PermissionTypes)] --> D
    D --> P[ImportPlan<br/>create / update / resign / skip]
    P --> UI[Admin preview page<br/>Pages/Admin/Members/Import]
    UI -->|confirm| AP[Applier<br/>MemberImportService.ApplyAsync]
    AP --> DB
    AP --> L[(SystemLog)]
    AP --> R[ImportResult]
```

The flow is deliberately split in two round trips. *Preview* reads from the source and the database
and produces a plan but writes nothing. *Apply* takes a plan the administrator has looked at and writes
it inside one transaction. The adapter is only involved in the first step; everything after the
`ImportBatch` is source-independent.

## 4. Contracts

All types live in `Logbogen.Core.Import`.

### 4.1 Canonical member

The adapter translates whatever the source returns into this record. Property names are English like
the rest of the new code; they map onto the Danish columns in section 5.

```csharp
public sealed record ImportedMember
{
    /// <summary>Stable identifier in the source system. Never shown to members.</summary>
    public required string ExternalId { get; init; }

    /// <summary>The member number members know and type in the logbook. Becomes MemberNumber when present and free.</summary>
    public long? MemberNumber { get; init; }

    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public string? Mail { get; init; }
    public DateTime? Birthday { get; init; }
    public MedlemsStatus Status { get; init; } = MedlemsStatus.Medlem;
    public string? EppLicenseNumber { get; init; }

    /// <summary>Group keys in the source (ids or names). Matched against TilladelsesTyper, see 5.5.</summary>
    public IReadOnlyCollection<string> Groups { get; init; } = Array.Empty<string>();
}

public sealed record ImportWarning(string? ExternalId, string Message);

public sealed record ImportBatch(
    string SourceName,
    DateTime FetchedAt,
    IReadOnlyList<ImportedMember> Members,
    IReadOnlyList<ImportWarning> Warnings);
```

The record holds only what Logbogen stores. Fields the source has but Logbogen does not (address,
phone, CPR number, payment status) are dropped in the adapter and never reach the pipeline, the
preview cache or the log. That keeps the GDPR surface equal to what the admin pages already handle.

### 4.2 Source adapter

```csharp
public interface IMemberImportSource
{
    /// <summary>Short name shown in the UI and written to Rowers.ExternalSource and the log, e.g. "Conventus".</summary>
    string Name { get; }

    ImportSourceCapabilities Capabilities { get; }

    /// <summary>Reads every member from the source. Throws ImportSourceException when the source cannot be read.</summary>
    Task<ImportBatch> FetchAsync(ImportRequest request, CancellationToken cancellationToken);
}

[Flags]
public enum ImportSourceCapabilities
{
    None = 0,
    NeedsUpload = 1,      // the page shows a file input and passes the stream in ImportRequest
    ProvidesGroups = 2,   // permissions can be synchronised
    ProvidesStatus = 4,   // resigned/passive comes from the source; otherwise existing statuses are left alone
}

/// <summary>What the admin page hands to the source. UploadedFile is only set for NeedsUpload sources.</summary>
public sealed record ImportRequest(Stream? UploadedFile = null, string? UploadedFileName = null);
```

An adapter is responsible for talking to its system, paging through results, mapping to
`ImportedMember`, normalising values (trim, lower-case mail, parse dates) and reporting rows it had to
skip as warnings. It knows nothing about `LogbogenContext`. When the source cannot be read (network,
credentials, unexpected payload) it throws `ImportSourceException`, whose message is safe to show to
an administrator and never contains the API key.

### 4.3 Pipeline service

```csharp
public interface IMemberImportService
{
    /// <summary>Fetches from the active source and compares with the database. Writes nothing.</summary>
    Task<ImportPlan> PreviewAsync(ImportRequest request, CancellationToken cancellationToken);

    /// <summary>Applies a plan from PreviewAsync in one transaction. Never throws for a failed import; see ImportResult.Failed.</summary>
    Task<ImportResult> ApplyAsync(ImportPlan plan, ImportApplyOptions options, CancellationToken cancellationToken);
}

public enum ImportChangeKind { Create, Update, Resign, Unchanged, Skipped }

public sealed record ImportFieldChange(string Field, string? Before, string? After);     // display strings
public sealed record ImportPermissionChange(long TilladelsesTypeID, string Name, bool Add);

public sealed record ImportChange(
    string Key,                                  // ExternalId, or "resign:{MemberNumber}"; stable across preview and apply
    ImportChangeKind Kind,
    long? MemberNumber,                          // existing MemberNumber, or the number a Create will get
    string DisplayName,
    IReadOnlyList<ImportFieldChange> Fields,
    IReadOnlyList<ImportPermissionChange> Permissions,
    string? Reason,                              // comma-separated codes for Skipped (ImportReasons / MemberValidation)
    ImportedMember? Incoming,                    // kept so Apply writes without fetching again; null for Resign
    DateTime? ExistingUpdatedAt);                // Rowers.UpdatedAt at preview time; Apply refuses rows edited since

public sealed record ImportPlan(string SourceName, DateTime FetchedAt,
    IReadOnlyList<ImportChange> Changes, IReadOnlyList<ImportWarning> Warnings)
{
    public int Count(ImportChangeKind kind);
    public bool HasWork { get; }                 // any Create/Update/Resign
}

public sealed record ImportApplyOptions(IReadOnlySet<string> ExcludedKeys, string PerformedBy);

public sealed class ImportResult
{
    public int Created, Updated, Resigned, PermissionsAdded, PermissionsRemoved;
    public List<string> Errors { get; }          // rows that could not be applied; the rest was still applied
    public bool Busy { get; set; }               // another import holds the lock; nothing was done
    public bool Failed { get; set; }             // rolled back; Errors holds the cause, counts are zero
}
```

The service and the adapter are scoped (they take `LogbogenContext`); the single active adapter is
resolved as `IMemberImportSource`. Only one is registered, so there is no runtime lookup by name.

## 5. Matching and diff rules

These rules are the heart of the design and are the same for every source. They are implemented in
`MemberImportService`; the same `ApplyFields` method both computes the preview diff and writes the
values at apply time, so the two cannot drift apart.

### 5.1 Identifying an existing member

In order:

1. `Rowers.ExternalSource == source.Name && Rowers.ExternalId == member.ExternalId` (columns from section 10).
2. `Rowers.MemberNumber == member.MemberNumber` when the source supplies a number. On a hit the external
   id is written to the row so step 1 matches next time.
3. No match: the member is new.

Mail is never used as a match key. Families share addresses and members change them.

### 5.2 Member numbers

`MemberNumber` is the number members use in the logbook client and it is not database-generated
(`ValueGeneratedNever`). The existing data uses the member system's numbers, so the import keeps doing
that:

- A new member with `MemberNumber` set gets that number if it is free.
- A new member without a number, or whose number is taken by someone else, gets `max(MemberNumber) + 1`,
  the same rule as `Pages/Admin/Members/Create.cshtml.cs`. The plan shows the assigned number so the
  administrator sees it before apply.
- An existing member's number is never changed by the import.

### 5.3 Protected rows

Rows with `MemberNumber <= 0` (the guest placeholders -1 and -2) and the numbers listed in
`Import:ProtectedMemberNumbers` (985814, the club itself, which owns the club boats) are never created,
updated or resigned by the import, even if the source contains them. They show up as *Skipped* with the
reason "Protected".

### 5.4 Field ownership

The import owns some columns and leaves the rest to the admin pages and the member. This is what makes
re-running an import safe.

| `Rowers` column | Import writes it | Rule |
|---|---|---|
| `MemberNumber` | on Create only | Section 5.2 |
| `ExternalSource`, `ExternalId` | yes | Always set to the active source and the external id |
| `FirstName`, `LastName` | yes | Required; trimmed; max 100 / 50 |
| `Email` | yes | Lower-cased, max 50; an empty value in the source clears it |
| `BirthDate` | yes | Date part only |
| `MemberStatus` | yes | Section 5.6; only when the source `ProvidesStatus` |
| `EppLicenseNumber` | yes, if the source has it | Not cleared when the source has no value |
| `CreatedAt` | on Create only | `DateTime.Now` |
| `UpdatedAt` | on every write | `DateTime.Now` |
| `Username`, `Password` | never | Login data is local |
| `PrivacyLevel`, `EmailOptInLevel` | on Create only (defaults as in Create page) | The member's own privacy choices |
| `Comment` | never | Admin notes |

A row is `Unchanged` when every import-owned field already has the incoming value and no permission
changes are needed. Comparison is ordinal after normalisation, dates by date only.

### 5.5 Permissions (`Permissions`)

`PermissionTypes` already has the column `ExternalGroup` (legacy name `ConventusGruppe`): the key of the group in the member
system that grants that permission type (test data: "Korttursstyrmand" ↔ `368439`). The import
treats it as *the external group key for the active source*.

For each member the differ computes:

- **Add**: the member is in a source group whose key matches a `TilladelsesTyper` row, and no
  `Permissions` row exists for that member and type.
- **Remove**: a `Permissions` row exists for a type *that has an external group key*, and the member
  is not in that group. Types without a key (test data: "IPP 1") are local and never removed.

`Import:PermissionMode` decides whether removals are computed at all:

| Mode | Behaviour |
|---|---|
| `AddOnly` (default) | Only additions are planned and applied. Safe when instructors grant permissions in Logbogen first. |
| `Mirror` | Removals are planned and applied too. Use when the member system is the single source of truth for releases. |

Group keys unknown to `TilladelsesTyper` are ignored silently; they are usually membership categories,
not permissions.

### 5.6 Status mapping and members missing from the source

| Source says | `MemberStatus` |
|---|---|
| active / paying member | `Medlem` |
| passive member | `Passiv` |
| resigned / cancelled / deleted | `Udmeldt` |
| anything the adapter cannot interpret | `Ukendt`, with a warning |

A person the source already lists as resigned and Logbogen has never seen is *Skipped* (reason
"AlreadyResigned"); there is nothing to create.

A member who exists locally with `ExternalSource == source.Name` but is absent from the batch is marked
`Resign` (status becomes `Udmeldt`) when `Import:MarkMissingAsResigned` is true (default). Members
created by hand (`ExternalSource` is null) are never resigned by the import, so a club can keep members
outside the member system. Nothing is ever deleted: trips, permissions and boat ownership reference
`Rowers` with `DeleteBehavior.Restrict`, and the history must stay.

### 5.7 Validation

Rows failing validation become `Skipped` with a reason and never block the rest of the batch:

- missing first or last name,
- a field longer than the column,
- two rows in the batch with the same `ExternalId` or the same `MemberNumber` (both are skipped),
- two rows that resolve to the same Logbogen member (the second is skipped).

The length and required rules live in `Logbogen.Core.Validation.MemberValidation`, which returns a
list of `(Field, Code, MaxLength)` errors. `Pages/Admin/Members/MemberRules.cs` turns them into
`ModelState` errors and the import uses the codes as skip reasons, so the limits are defined once.
The admin page localises every reason code with the resource key `ImportReason_{code}`.

## 6. Apply

`ApplyAsync` runs inside `Db.Database.BeginTransactionAsync()`:

1. Take the process-wide `ImportLock` (a singleton holding a `SemaphoreSlim(1, 1)`) without waiting.
   If it is already held, return a result with `Busy` set; the page tells the administrator an import
   is running.
2. For every Create/Update/Resign change whose key is not in `ExcludedKeys`:
   - `Create`: new `Rowers` row with the defaults from section 5.4, plus `Permissions` rows. If the
     number has been taken since the preview the row is reported in `Errors` and skipped.
   - `Update`: load the row, check `UpdatedAt` equals the value the plan was built from; if someone
     edited the member in the meantime the change is reported in `Errors` and skipped, nothing else
     is affected. Permission adds and removes as planned.
   - `Resign`: set `MemberStatus = Udmeldt`, `UpdatedAt = now`.
3. Collect the per-member log events (section 7).
4. `SaveChangesAsync`, commit, log the collected events, release the lock. After a rollback they are not logged.
5. Evict the `Medlemmerklient` and `Medlemmeradmin` entries from `IMemoryCache` so the logbook client
   sees the new list on its next call (`MembersController` caches for one second, so this is cheap
   insurance rather than a necessity).

Any exception rolls the transaction back; the database is then exactly as it was before the import.
The result comes back with `Failed` set and the cause in `Errors`, and a `MedlemsImportFejlede` row is
logged.

## 7. Logging

Everything is logged through `ILogger<MemberImportService>`, which also writes to the `SystemLog` table
(`Docs/Concepts/Logging.md`): diagnostics (counts, adapter retries, exceptions) and the audit trail that
administrators can read at `/Admin/Site/Log` and on the import page ("Sidste import"). Members and administrators are
identified by member number only:

| Event | `LogStatusKoder` | `MemberNumber` |
|---|---|---|
| Import started: source, who | `MedlemsImportStartet = 30` | none |
| Member created by import | existing `NytMedlem` | the member |
| Member fields updated by import | existing `DataRedigeret` | the member |
| Member status changed or resigned by import | existing `StatusSkift` | the member |
| Import finished: counts | `MedlemsImportAfsluttet = 31` | none |
| Import failed: exception type | `MedlemsImportFejlede = 32` | none |

Per-member messages start with the source name ("Import fra Conventus: 1001 opdateret: Mail, Foedselsdag") so they can
be told apart from manual edits in the admin pages. The log keeps the Danish field names the columns had before
they were renamed to English (`MemberImportService.LogFieldNames`).

## 8. Configuration and registration

`appsettings.json`:

```json
"Import": {
  "Source": "Conventus",
  "MarkMissingAsResigned": true,
  "PermissionMode": "AddOnly",
  "ProtectedMemberNumbers": [ 985814 ],
  "Conventus": {
    "BaseUrl": "https://www.conventus.dk/dataudv/api/",
    "Forening": "",
    "Key": "",
    "Types": "medlem",
    "IncludeLeaderGroups": true,
    "UseAltIdAsMemberNumber": false,
    "ActiveGroups": [],
    "EppLicenseField": "",
    "TimeoutSeconds": 60
  },
  "Csv": {
    "Delimiter": ";",
    "DateFormat": "",
    "Columns": {
      "ExternalId": "Medlemsnr",
      "MemberNumber": "Medlemsnr",
      "FirstName": "Fornavn",
      "LastName": "Efternavn",
      "Mail": "Mail",
      "Birthday": "Foedselsdag",
      "Status": "Status",
      "Groups": "Grupper",
      "EppLicenseNumber": "EPPLicensNummer"
    },
    "StatusValues": {
      "Aktiv": "Medlem",
      "Passiv": "Passiv",
      "Udmeldt": "Udmeldt"
    }
  }
}
```

`Key` (the Conventus API key) is left empty in the committed file and supplied through
`dotnet user-secrets` in development and the environment variable `Import__Conventus__Key` in
production, exactly like the connection string should be. `Source` selects the adapter: `Conventus`,
`Csv` (section 9.2; the `Csv` section is only read then) or `None`/empty, which runs the site without a
member system so the import page explains which setting to fill in.

Registration mirrors the `Database:Provider` switch in `Program.cs`: one call, fail fast on an unknown
value.

```csharp
// Logbogen.Core/Import/ServiceCollectionExtensions.cs
public static IServiceCollection AddMemberImport(this IServiceCollection services, IConfiguration configuration)
{
    var section = configuration.GetSection("Import");
    services.Configure<ImportOptions>(section);
    services.AddSingleton<ImportLock>();
    services.AddScoped<IMemberImportService, MemberImportService>();

    switch (section["Source"]?.Trim().ToLowerInvariant())
    {
        case "conventus":
            services.Configure<ConventusOptions>(section.GetSection("Conventus"));
            services.AddHttpClient<ConventusClient>(/* BaseAddress and Timeout from ConventusOptions */);
            services.AddScoped<IMemberImportSource, ConventusMemberImportSource>();
            break;
        case "csv":
            services.Configure<CsvOptions>(section.GetSection("Csv"));
            services.AddScoped<IMemberImportSource, CsvMemberImportSource>();
            break;
        case null or "" or "none":
            services.AddScoped<IMemberImportSource, NoMemberImportSource>();
            break;
        default:
            throw new InvalidOperationException($"Unsupported import source '{section["Source"]}'.");
    }
    return services;
}
```

`Logbogen.Core.csproj` got two package references for this: `Microsoft.Extensions.Http` (for
`AddHttpClient`) and `Microsoft.Extensions.Options.ConfigurationExtensions` (for
`services.Configure<T>(section)`). Logging and caching abstractions were already there through EF Core.

## 9. Source adapters

### 9.1 Conventus REST API (`Sources/Conventus`) — implemented

Conventus is the member system the existing schema was built against (`PermissionTypes.ExternalGroup`).
Its address book API is documented at https://www.conventus.dk/vejledninger/#dokument/12877. One GET
returns every member as XML, sorted by name, with no paging:

```
GET https://www.conventus.dk/dataudv/api/adressebog/get_medlemmer.php
    ?forening={Forening}&key={Key}&relationer=true&relationer_aktiv=true&type=medlem
```

```xml
<conventus>
  <medlemmer>
    <medlem>
      <id>546345</id> <alt_id/> <type>medlem</type> <koen>mand</koen>
      <navn>Peter Hansen Jensen</navn>
      <adresse1/> <adresse2/> <postnr/> <postnr_by/> <kommune/> <kommune_navn/> <tlf/> <mobil/>
      <email>peter@jensen.dk</email> <birth>1972-07-24</birth>
      <individuel1/> … <individuel5/>
      <off_navn/> … <off_email/> <mangler_bekraeftelse>false</mangler_bekraeftelse> <slettet>false</slettet>
      <relationer>
        <leder><gruppe>654</gruppe></leder>
        <medlem><gruppe>789</gruppe><gruppe>321</gruppe></medlem>
        <venteliste><gruppe>987</gruppe></venteliste>
      </relationer>
    </medlem>
  </medlemmer>
</conventus>
```

`ConventusClient` wraps an `HttpClient` from `IHttpClientFactory` (base address and timeout from
`ConventusOptions`), retries twice on 5xx and connection errors, and turns every failure into an
`ImportSourceException` without the key in it. `ConventusMemberImportSource` maps the XML
(capabilities `ProvidesGroups | ProvidesStatus`):

| Conventus | `ImportedMember` | Rule |
|---|---|---|
| `id` | `ExternalId`, `MemberNumber` | The Conventus id is the member number, unless `UseAltIdAsMemberNumber` picks `alt_id`. |
| `navn` | `FirstName`, `LastName` | One full name in Conventus. The last word becomes `LastName`, the rest `FirstName` ("Peter Hansen" / "Jensen"). A single word is a first name only and is skipped by validation. |
| `email` | `Mail` | Trimmed, lower-cased, empty → null. |
| `birth` | `Birthday` | `yyyy-MM-dd`; anything else gives a warning and no birthday. |
| `slettet` | `Status` | `true` → `Udmeldt`. Otherwise `Medlem`, or `Passiv` when `ActiveGroups` is set and the member is in none of those groups. |
| `relationer/medlem/gruppe` (+ `leder` when `IncludeLeaderGroups`) | `Groups` | Group ids, matched against `PermissionTypes.ExternalGroup`. Waiting lists are ignored. |
| element named by `EppLicenseField` (e.g. `individuel1`) | `EppLicenseNumber` | Optional. |

Deleted members are not requested (`slettet` defaults to false in the API), so a member who is
removed in Conventus disappears from the batch and is handled by the "missing from source" rule.
Address, phone and the module-specific fields are dropped in the adapter.

### 9.2 CSV upload (`Sources/Csv`) — implemented

For a club whose member system has no API, or to get started before the API access is in place: the
administrator uploads the system's CSV export on the import page, which handles `NeedsUpload` sources
(file input, stream passed in `ImportRequest`). `CsvMemberImportSource` (name `CSV`, the value written
to `ExternalSource`) reads the whole stream and maps it with the rules below; the pipeline does the rest
exactly as for Conventus.

Capabilities: `NeedsUpload`, plus `ProvidesGroups` and `ProvidesStatus` when `Import:Csv:Columns`
names a column for groups and for status. A club whose export has no status column leaves `Status`
empty in the configuration, and existing statuses are then left alone (section 5.4). The capabilities
follow the configuration rather than the uploaded file, so that preview and apply, which run in
separate requests, agree.

- **Encoding**: a UTF-8 (or UTF-16) byte order mark wins; without one the bytes are read as UTF-8 when
  every sequence is valid, otherwise as Windows-1252, which is what Danish Excel still writes. Pure
  ASCII reads the same either way.
- **Format**: a header row followed by one row per member, fields separated by `Import:Csv:Delimiter`
  (`;` by default; `,`, or `\t`/`tab` for a tab-separated export). A field may be wrapped in double
  quotes to contain the delimiter, line breaks or quotes (doubled), as Excel writes them. Rows end with
  CRLF or LF; blank rows are skipped.
- **Columns**: `Import:Csv:Columns` maps each `ImportedMember` field to a header name (compared ignoring
  case), so a club does not need code changes to accept its system's export format. `ExternalId`,
  `FirstName` and `LastName` must be configured; the others may be left empty when the file has no such
  column. One header may serve two fields (`ExternalId` and `MemberNumber` are both `Medlemsnr` by
  default). Columns in the file that are not mapped are ignored. A configured column that is missing
  from the file is an `ImportSourceException` naming the missing and the found columns, which also
  catches a wrong delimiter.
- **Values**: ids and names are trimmed; mail is lower-cased and empty becomes null; the member number
  must be an integer (otherwise a warning and no number); the birthday is tried against
  `Import:Csv:DateFormat` (optional) and then `yyyy-MM-dd`, `dd-MM-yyyy`, `dd.MM.yyyy`, `dd/MM/yyyy` and
  their single-digit variants, and an unparsable date gives a warning and no birthday.
- **Status**: the cell is looked up in `Import:Csv:StatusValues` (`"Aktiv" → Medlem`, `"Passiv" →
  Passiv`, `"Udmeldt" → Udmeldt`, ignoring case), then among the `MedlemsStatus` names; anything else,
  including an empty cell, becomes `Ukendt` with a warning (section 5.6).
- **Groups**: a list separated by `|` or `,` (quote the cell when the delimiter is `,`), matched against
  `PermissionTypes.ExternalGroup` like the Conventus group ids.
- **Licence number**: trimmed, empty becomes null and then never clears an existing value.

Rows are never dropped in the adapter: a missing id or name goes through to the pipeline, which shows
the row as *Skipped* with a reason, so the administrator sees it in the preview instead of losing it.

This adapter doubles as the test fixture format for the pipeline; the sample files live in
`Logbogen.Tests/Import/Fixtures/Csv/` in UTF-8 with BOM, UTF-8 without BOM and Windows-1252.

### 9.3 Adding another system

1. Create `Logbogen.Core/Import/Sources/<Name>/` with an `IMemberImportSource` implementation and, for
   a REST source, a typed `HttpClient` class and an options record.
2. Add a `case` in `AddMemberImport`.
3. Add the configuration section.
4. Add recorded sample responses under `Logbogen.Tests/Import/Fixtures/<Name>/` and an adapter test.
5. If the source has groups, fill the external group keys into `TilladelsesTyper`.

Nothing in the pipeline, the migration or the admin page changes.

## 10. Schema changes

`Rowers` has two nullable columns so matching is independent of the member number:

| Column | Type | Purpose |
|---|---|---|
| `ExternalSource` | `nvarchar(45)` null | Name of the source that created or last updated the row (`"Conventus"`). Null for members created by hand. |
| `ExternalId` | `nvarchar(100)` null | The source's own id for the member. |

Plus an index on `(ExternalSource, ExternalId)`. It is deliberately *not* unique: SQL Server treats NULLs
as equal in unique indexes (which would allow only one hand-made member) and filtered indexes are not
portable to MySQL. The pipeline rejects duplicate external ids itself. The migration is
`MemberImportColumns` (since squashed into `InitialCreate`), created the usual way (`Docs/DB.md`) and applied with `dotnet ef database update`.

`MemberRules.Bindable` does *not* include the two columns; the Details page shows them read-only
("Importeret fra", "Eksternt id") and they are only ever written by the import.

A run-history table (`MedlemsImportKoersler`: id, source, started, finished, performed by, counts,
error text) is deferred to phase 3; until then the SystemLog rows from section 7 provide the history and
the import page shows the most recent `MedlemsImportAfsluttet` row as "Sidste import".

## 11. Admin page

`Pages/Admin/Members/Import.cshtml` with `ImportModel : AdminPageModel`, injected with
`IMemberImportService`, `IMemberImportSource` (for name and capabilities) and `IMemoryCache`. It follows
the admin conventions: title row "MEDLEMMER / IMPORTÉR MEDLEMMER · Conventus", grey list rows, outline
and teal buttons, Danish and English texts from the shared resources, no delete anywhere.

**Step 1, GET `/Admin/Members/Import`.** Shows the active source name, the last import (from the
SystemLog), and a short explanation. For a `NeedsUpload` source there is a file input. One button:
*Vis ændringer* (teal), disabled when no source is configured.

**Step 2, handler `Preview` (POST).** Calls `PreviewAsync`. The plan is put in `IMemoryCache` under a
new GUID token for 15 minutes and the token goes into a hidden field. The page renders:

- a summary strip with the counts per kind (Nye, Ændrede, Udmeldte, Uændrede, Sprunget over) and the
  adapter's warnings;
- the changes as list rows grouped by kind, each with a checkbox (ticked by default), the member number
  and name, and the field changes in muted text (old value struck through, then the new value;
  "+ Korttursstyrmand" / "− Langtursstyrmand" for permissions). Create rows list only mail, birthday,
  status and licence number, since the name and ids are already in the row. `Unchanged` rows are only
  counted; `Skipped` rows show their localised reason and have no checkbox;
- buttons *Importér* (teal, disabled when there is nothing to write) and *Annuller* (outline).

The plan contains personal data, so it lives only in the process memory cache and expires; it is never
written to disk or to `TempData`.

**Step 3, handler `Apply` (POST).** Reads the token and the ticked keys. If the cache entry is gone,
the page says the preview has expired and offers to run it again. Otherwise it calls `ApplyAsync`,
removes the cache entry and renders the result in the dialog style used by Details: counts, errors if
any, and links back to the member list or to a new import. A fetch failure in step 2 is shown as an
error above the form with the adapter's message.

There is no authentication in the admin area yet. The import page is exposed exactly like Create and
Edit today and is covered by the same `options.Conventions.AuthorizeFolder("/Admin")` when
authentication is introduced; it needs no extra work then.

## 12. Testing

`Logbogen.Tests` (xUnit; `dotnet test Logbogen.slnx`) covers the import. It references Core only and
needs no database server:

- **Pipeline tests** (`MemberImportServicePreviewTests`, `MemberImportServiceApplyTests`) run
  `MemberImportService` against `LogbogenContext` on SQLite in-memory with a stub `IMemberImportSource`
  and a recording log (`SystemLogRecorder`, `Import/TestSupport/`). `TestDatabase` creates one database per test
  from the model's own create script, with two SQLite adjustments: `nvarchar(max)` becomes `TEXT` and
  index names are prefixed with the table because the model reuses names such as `IDX_BoatTypeId` and SQLite
  index names are database-wide. Preview: a new member gets its number, a number taken by an earlier
  create falls back to max+1, the number of an existing member matches that member and writes the
  external id, protected rows are untouched, a missing member becomes Resign (and is left alone when
  hand-made, from another source or with `MarkMissingAsResigned` off), a second run is all `Unchanged`,
  permission add under `AddOnly` and add/remove under `Mirror`, validation and duplicate skips. Apply:
  rows, permissions and log events written and the member list cache evicted, the `UpdatedAt`
  concurrency check reports an error and leaves the row alone, unticked keys are honoured, `Busy` while
  the lock is held, a number taken since the preview is reported, and a failing save rolls everything
  back with a `MedlemsImportFejlede` row.
- **Adapter tests**: `ConventusMemberImportSourceTests` serves the recorded
  `Import/Fixtures/Conventus/get_medlemmer.xml` through a fake `HttpMessageHandler` (name splitting,
  `slettet`, group relations, invalid dates, the options, the request URL, readable errors without the
  key). `CsvMemberImportSourceTests` reads the same member list from `Import/Fixtures/Csv/` as `;`/UTF-8
  with BOM, `,`/UTF-8 without BOM and `;`/Windows-1252, plus inline files for column mapping, status
  names, date formats, quoting and the error cases.
- **Page test** (optional, not written): `WebApplicationFactory` with a fake source, post Preview,
  assert the counts.

Before the tests existed the pipeline was exercised manually against a local stand-in for the Conventus API
(a static XML file served over HTTP, `Import:Conventus:BaseUrl` pointed at it in
`appsettings.Development.json`): create with permissions, update with field and permission diffs,
resign of a missing member, skipped protected/invalid/resigned rows, warnings, idempotent second run,
unticked rows left alone, and a readable error when the API is unreachable.

## 13. Phases

| Phase | Delivers | Status |
|---|---|---|
| 1 | Contracts, `MemberImportService`, validation in Core, migration for the two columns, import page, resource texts. The *Importér* button works. | Done, including the CSV adapter (9.2) and the automated tests (12). |
| 2 | Conventus adapter and permission sync (`AddOnly` and `Mirror`), `ExternalGroup` (then `ConventusGruppe`) as the external group key. | Done. |
| 3 | `MedlemsImportKoersler` run history, a `BackgroundService` that runs `PreviewAsync` + `ApplyAsync` on a schedule from configuration (`Import:Schedule`), and a push over `LogbookWebSockets` so open logbook clients refresh their member list after an import. | Planned. |

Phase 3 reuses the service unchanged; the only new piece is who calls it.

## 14. Open questions

- **Conventus API access**: the club's `forening` id and API key (Conventus → Dataudveksling → API).
  The first real run should be a preview only, to see how many members match by number.
- **Member numbers**: confirm that `MemberNumber` in the production database equals the Conventus
  member id for all imported members. If not, the first import will match nothing by number and
  create duplicates; in that case a one-off mapping (Conventus id → MemberNumber) is written to
  `ExternalId` first, or `UseAltIdAsMemberNumber` is used if the club keeps its numbers in `alt_id`.
- **Name splitting**: Conventus has one `navn` field; "last word is the surname" is right for most
  Danish names but not for double surnames without a hyphen. Those members are corrected by hand once
  and the import then keeps writing the same split, so they will show up as changed on every run until
  Conventus and Logbogen agree.
- **Permission mode**: whether instructors register releases in Conventus or in Logbogen decides the
  default for `PermissionMode`.
- **Membership categories**: whether juniors, family or passive memberships should map to `Passiv`
  via `ActiveGroups`, and which Conventus groups those are.
