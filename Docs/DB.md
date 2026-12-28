# Database

The project uses SQL Server as the database. The connection string is stored in the `appsettings.json` file of the `Logbogen.Client` project. The Entity Framework Core (EF Core) is used as the Object-Relational Mapper (ORM) to interact with the database.

If one want to use a different database, you can change the connection string in the `appsettings.json` file and update the EF Core provider accordingly. Changes in the code may be necessary to accommodate the new database provider, such as updating the `LogbogenContext` configuration and any database-specific features.

## Install ef tool

The Entity Framework Core (EF Core) command-line tools are used to manage database migrations and updates. To install the EF Core tools globally, run the following command in your terminal:

```dotnet tool install --global dotnet-ef```

## Create db

Run in Powershell in the solution folder:
```dotnet ef migrations add InitialCreate --project ./Logbogen.Core --startup-project ./Logbogen.Client```

The migrations were squashed into one `InitialCreate` in December 2026. The migrations named further down
(`Admins`, `RenameTablesToEnglish`, `DropSiteLog`, ...) are part of it and no longer exist as files. It keeps the id
`20260406090130_InitialCreate`, so a database that had all the old migrations applied is up to date as it is; the
extra rows in `__EFMigrationsHistory` are harmless. A SQL Server database that was missing some of the old
migrations also looks up to date but is not: recreate it.

## Update db
```dotnet ef database update --project ./Logbogen.Core --startup-project ./Logbogen.Client```

## Table names

Migration `RenameTablesToEnglish` gave the tables English names; indexes and foreign keys kept their names. The
C# entity classes and `DbSet` properties carry the table names too (`Rowers`, `db.Rowers`), and so do the
navigation properties named after an entity (`Boats.Rowers`, `Rowers.Permissions`, `Trips.Destinations`).
Entity classes are plural like the tables. In the admin pages under `Pages/Admin/Boats`, `BoatTypes`,
`BoatCategories`, `BoatDifficulties` and `Destinations` the folder namespace has the same name as the entity, so those files put
`using Logbogen.Core.Data;` inside the namespace. The kiosk API DTOs (`LogMedlem.BaadTyper`, `.Destinationer`,
`LogTur.Destination`) keep their names: the TypeScript client reads them.

| Old table | Table and C# entity |
|---|---|
| `BaadKategorier` | `BoatCategories` |
| `BaadTyper` | `BoatTypes` |
| `BaadSvaerhed` | `BoatDifficulties` |
| `Baadliste` | `Boats` |
| `BaadReservationer` | `BoatReservations` |
| `Destination` | `Destinations` |
| `Medlemmer` | `Rowers` |
| `Ture` | `Trips` |
| `Turdeltagere` | `TripParticipants` |
| `TilladelsesTyper` | `PermissionTypes` |
| `Tilladelser` | `Permissions` |
| `Admins` | unchanged |
| `SiteLog` | dropped by `DropSiteLog` |
| (new) | `SystemLog`: ILogger entries, see `Docs/Concepts/Logging.md`. Replaces `SiteLog` |

## Rowers column names

Migration `RenameRowerColumnsToEnglish` gave the `Rowers` columns English names, and renamed the indexes
`IDX_Medlemsnr` and `IDX_EksternKilde_EksterntID` to `IDX_MemberNumber` and `IDX_ExternalSource_ExternalId`. The
C# properties on `Rowers` have the same names as the columns. The member number columns in other tables, and
their C# properties, keep their Danish names (`Medlemsnr` in `SiteLog`, since dropped); `Boats.OwnerMemberNumber`, `Permissions.MemberNumber` and
`TripParticipants.MemberNumber` were renamed later (see below).

| Old column | Column and C# property |
|---|---|
| `Medlemsnr` | `MemberNumber` |
| `Fornavn` | `FirstName` |
| `Efternavn` | `LastName` |
| `Mail` | `Email` |
| `Brugernavn` | `Username` |
| `Kodeord` | `Password` |
| `Opdateret` | `UpdatedAt` |
| `Oprettet` | `CreatedAt` |
| `MedlemsStatus` | `MemberStatus` |
| `Foedselsdag` | `BirthDate` |
| `PrivatNiveau` | `PrivacyLevel` |
| `MailModtagelseNiveau` | `EmailOptInLevel` |
| `Kommentar` | `Comment` |
| `EPPLicensNummer` | `EppLicenseNumber` |
| `EksternKilde` | `ExternalSource` |
| `EksterntID` | `ExternalId` |
| `PasswordHash`, `PasswordSetAt`, `ExternalLoginId`, `FailedLoginAttempts`, `LockedOutUntil`, `LastLoginAt` | unchanged |

## Trips column names

Migration `RenameTripColumnsToEnglish` gave the `Trips` columns and indexes English names; the C# properties on
`Trips` have the same names. The foreign key names (`fk_baadID`, `fk_destinationsID`) keep their names. The trip id
column in `TripParticipants` was renamed later (see below).

| Old column | Column and C# property |
|---|---|
| `turID` | `TripId` |
| `baadID` | `BoatId` |
| `antalKm` | `DistanceKm` |
| `startTidspunkt` | `StartTime` |
| `tilstand` | `State` |
| `destination` | `DestinationText` (free text; the `Destinations` navigation is the chosen destination) |
| `destinationsID` | `DestinationId` |
| `afslutTidspunkt` | `EndTime` |
| `oprettetAf` | `CreatedByMemberNumber` |

| Old index | Index |
|---|---|
| `baadID` | `IDX_BoatId` |
| `idx_destinationsID` | `IDX_DestinationId` |
| `idx_starttid` | `IDX_StartTime` |
| `Ture_Km_IDX` | `IDX_DistanceKm` |

## Destinations column names

Migration `RenameDestinationColumnsToEnglish` gave the `Destinations` columns English names; the C# properties
on `Destinations` have the same names. The foreign key `fk_destinationsID` on `Trips` keeps its name.

| Old column | Column and C# property |
|---|---|
| `destinationsID` | `DestinationId` |
| `navn` | `Name` |
| `afstand` | `DistanceKm` |

## BoatReservations column names

Migration `RenameReservationColumnsToEnglish` gave the `BoatReservations` columns English names and renamed the
index `BaadReservation_BaadId` to `IDX_BoatId`; the C# properties on `BoatReservations` have the same names. The
foreign key `BaadReservationer_BaadId_fk` keeps its name. The kiosk API DTO `LogReservation` keeps its Danish
property names (`Titel`, `Besked`, `Start`, `Slut`): the TypeScript client reads them.

| Old column | Column and C# property |
|---|---|
| `ReservationsId` | `ReservationId` |
| `BaadId` | `BoatId` |
| `Start` | `StartTime` |
| `Slut` | `EndTime` |
| `Besked` | `Message` |
| `Titel` | `Title` |
| `Visning` | `Display` |

## BoatCategories, BoatTypes, BoatDifficulties and TripParticipants column names

Migration `RenameBoatTypeAndParticipantColumnsToEnglish` gave the columns and indexes of these four tables English
names; the C# properties have the same names as the columns. The foreign key names (`fk_baadKategoriID`,
`fk_bs_BaadTypeID`, `fk_Medlemsnr`, `fk_TurID`) keep their names. The foreign key columns in `Boats` were renamed later (see below). The kiosk API DTOs (`LogBaadType`, ...) keep their Danish property names: the
TypeScript client reads them.

| Table | Old column | Column and C# property |
|---|---|---|
| `BoatCategories` | `baadKategoriID` | `BoatCategoryId` |
| `BoatCategories` | `titel` | `Title` |
| `BoatTypes` | `baadTypeID` | `BoatTypeId` |
| `BoatTypes` | `titel` | `Title` |
| `BoatTypes` | `beskrivelse` | `Description` |
| `BoatTypes` | `baadKategoriID` | `BoatCategoryId` |
| `BoatTypes` | `raekkefoelge` | `SortOrder` |
| `BoatDifficulties` | `SvaerhedID` | `DifficultyId` |
| `BoatDifficulties` | `Titel` | `Title` |
| `BoatDifficulties` | `Eksempel` | `Example` |
| `BoatDifficulties` | `Beskrivelse` | `Description` |
| `BoatDifficulties` | `BaadTypeID` | `BoatTypeId` |
| `TripParticipants` | `turdeltagerID` | `TripParticipantId` |
| `TripParticipants` | `turID` | `TripId` |
| `TripParticipants` | `Medlemsnr` | `MemberNumber` |

| Table | Old index | Index |
|---|---|---|
| `BoatCategories` | `baadKategoriID` | `IDX_BoatCategoryId` |
| `BoatTypes` | `baadTypeID` | `IDX_BoatTypeId` |
| `BoatTypes` | `baadKategoriID` | `IDX_BoatCategoryId` |
| `BoatDifficulties` | `idx_bs_BaadTypeID` | `IDX_BoatTypeId` |
| `TripParticipants` | `turID` | `IDX_TripId` |
| `TripParticipants` | `fk_Medlemsnr_idx` | `IDX_MemberNumber` |

## Boats column names

Migration `RenameBoatColumnsToEnglish` gave the `Boats` columns and indexes English names; the C# properties on
`Boats` have the same names. The foreign key names (`fk_baadTypeID`, `fk_bl_SvaerhedID`, `fk_ejer`) keep their
names. The kiosk API DTO `LogBaad` keeps its Danish property names (`Navn`, `AntalPersoner`, ...): the TypeScript
client reads them.

| Old column | Column and C# property |
|---|---|
| `baadID` | `BoatId` |
| `antalPersoner` | `Seats` |
| `navn` | `Name` |
| `raekkeFolge` | `SortOrder` |
| `baadTypeID` | `BoatTypeId` |
| `tilstand` | `State` |
| `styrmand` | `Coxswain` |
| `besked` | `Message` |
| `kommentar` | `Comment` |
| `anskaffelsesAar` | `AcquisitionYear` |
| `levetid` | `LifetimeYears` |
| `pris` | `Price` |
| `leverandoer` | `Supplier` |
| `producent` | `Manufacturer` |
| `produkt` | `Product` |
| `historik` | `History` |
| `rettighed` | `Permission` |
| `beskrivelse` | `Description` |
| `MedlemsNr` | `OwnerMemberNumber` |
| `minVaegt` | `MinWeightKg` |
| `maxVaegt` | `MaxWeightKg` |
| `placering` | `Location` |
| `SvaerhedID` | `DifficultyId` |
| `laengde` | `LengthM` |

| Old index | Index |
|---|---|
| `baadID` | `IDX_BoatId` |
| `baadTypeID` | `IDX_BoatTypeId` |
| `fk_ejer_idx` | `IDX_OwnerMemberNumber` |
| `idx_bl_SvaerhedID` | `IDX_DifficultyId` |

Migration `MakeBoatDifficultyNullable` made `Boats.DifficultyId` nullable without a default. `NULL` means that the
boat has no difficulty; the migration changed the old default `0` to `NULL`.

## PermissionTypes and Permissions column names

Migration `RenamePermissionColumnsToEnglish` gave the columns and indexes of these two tables English names; the
C# properties have the same names as the columns. The foreign key names (`medlemsNr`, `Tilladelse_Type_fk`) keep
their names. `ExternalGroup` is the import's external group key (the Conventus group id).

| Table | Old column | Column and C# property |
|---|---|---|
| `PermissionTypes` | `tilladelsesTypeID` | `PermissionTypeId` |
| `PermissionTypes` | `navn` | `Name` |
| `PermissionTypes` | `ConventusGruppe` | `ExternalGroup` |
| `Permissions` | `tilladelsesID` | `PermissionId` |
| `Permissions` | `tilladelsesTypeID` | `PermissionTypeId` |
| `Permissions` | `Medlemsnr` | `MemberNumber` |
| `Permissions` | `Oprettet` | `CreatedAt` |

| Table | Old index | Index |
|---|---|---|
| `Permissions` | `tilladelsesTypeID_idx` | `IDX_PermissionTypeId` |
| `Permissions` | `medlemsNr_idx` | `IDX_MemberNumber` |

## Indexes

Migration `ImprovePerformanceIndexes` (December 2026) changed the indexes after measuring the kiosk and statistics
queries on a database with 130,000 trips. It creates the new indexes before it drops the old ones, because MySQL
refuses to drop an index that a foreign key needs until another index starts with the same column.

| Table | Index | Why |
|---|---|---|
| `TripParticipants` | `IDX_TripId_MemberNumber`, `IDX_MemberNumber_TripId` (new) | Replace `IDX_TripId` and `IDX_MemberNumber`. They cover the join between trips and rowers in both directions |
| `Trips` | `IDX_State_StartTime` (new) | Trips under way (the websocket's list scanned the whole table before) and completed trips in a period (statistics API) |
| `Rowers` | `IDX_MemberStatus` (new) | Current members only, and the query planner learns how many rowers that is |
| `SystemLog` | `IDX_EventName` (new) | The log viewer's event filter and "last import" |
| `Rowers`, `Boats`, `BoatTypes`, `BoatCategories` | `IDX_MemberNumber`, `IDX_BoatId`, `IDX_BoatTypeId`, `IDX_BoatCategoryId` (dropped) | Duplicates of the primary key |

`Trips.IDX_DistanceKm` is not used by any query in LogBook. It is kept because other systems read the same database.

## MySQL

The migrations are generated for SQL Server and cannot be run against MySQL.

`appsettings.Development.json` selects MySQL, so `dotnet ef migrations add` would scaffold against the MySQL
provider. Generate migrations for SQL Server: `$env:Database__Provider = "SqlServer"` first.

The `MySql.EntityFrameworkCore` provider must match the EF Core major version. There is no build for EF Core
11.0.0 yet (11.0.0-preview fails at runtime as well), so the EF Core packages stay on 10.0.13 while the app
targets .NET 11. After changing EF versions, run `dotnet clean` before building: an incremental build can leave
the newer EF dlls in `bin`.
