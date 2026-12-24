-- Upgrades a MySQL clone of the original (legacy) Logbogen database to the current EF Core model.
--
-- The EF migrations in Logbogen.Core/Migrations are generated for SQL Server, so they cannot be run against
-- MySQL with `dotnet ef database update`. This script does by hand what the migrations after InitialCreate do
-- (InitialCreate itself was reverse engineered from the legacy schema, which already has those tables), and then
-- records all migrations in __EFMigrationsHistory.
--
-- The migrations were later squashed into one InitialCreate with the same id (Docs/DB.md). The other ids recorded
-- below no longer exist as files; they show how far a database has come through this script.
--
-- Run it once, after taking a backup:
--   mysqldump --single-transaction --routines --triggers logbogen > logbogen_backup.sql
--   mysql logbogen < Docs/MySqlUpgradeFromLegacy.sql
--
-- MySQL commits DDL implicitly, so a failure half way leaves a partly upgraded database: restore the backup.

-- 20261016171338_MemberImportColumns and 20261024165231_Admins: new columns on Medlemmer.
ALTER TABLE Medlemmer
    ADD COLUMN EksternKilde        varchar(45)  NULL,
    ADD COLUMN EksterntID          varchar(100) NULL,
    ADD COLUMN ExternalLoginId     varchar(200) NULL,
    ADD COLUMN FailedLoginAttempts int          NOT NULL DEFAULT 0,
    ADD COLUMN LastLoginAt         datetime     NULL,
    ADD COLUMN LockedOutUntil      datetime     NULL,
    ADD COLUMN PasswordHash        varchar(200) NULL,
    ADD COLUMN PasswordSetAt       datetime     NULL,
    ADD INDEX IDX_EksternKilde_EksterntID (EksternKilde, EksterntID),
    ADD INDEX IDX_ExternalLoginId (ExternalLoginId);

-- 20261024165231_Admins: the Admins table.
CREATE TABLE Admins (
    AdminId      bigint       NOT NULL AUTO_INCREMENT,
    MemberNumber bigint       NOT NULL,
    CreatedAt    datetime     NOT NULL,
    CreatedBy    varchar(100) NOT NULL,
    CONSTRAINT PK_Admins PRIMARY KEY (AdminId),
    CONSTRAINT UX_Admins_MemberNumber UNIQUE (MemberNumber),
    CONSTRAINT fk_Admins_MemberNumber FOREIGN KEY (MemberNumber) REFERENCES Medlemmer (Medlemsnr) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 20261029140533_RemoveKlubId: the single-club app no longer has klubID.
ALTER TABLE Turdeltagere   DROP INDEX IDX_Klubid, DROP COLUMN klubID;
ALTER TABLE Medlemmer      DROP INDEX klubID,     DROP COLUMN klubID;
ALTER TABLE Ture           DROP COLUMN klubID;
ALTER TABLE BaadTyper      DROP COLUMN klubID;
ALTER TABLE Baadliste      DROP COLUMN klubID;
ALTER TABLE BaadKategorier DROP COLUMN klubID;

-- Legacy Medlemmer columns that InitialCreate never modelled (the SQL Server schema does not have them).
ALTER TABLE Medlemmer
    DROP COLUMN Adresse,
    DROP COLUMN Postnr,
    DROP COLUMN Bynavn,
    DROP COLUMN Telefon,
    DROP COLUMN Mobil,
    DROP COLUMN Besog,
    DROP COLUMN FacebookID,
    DROP COLUMN SenesteBesog,
    DROP COLUMN ConventusNavn,
    DROP COLUMN ConventusAdresse,
    DROP COLUMN ConventusPostnr,
    DROP COLUMN ConventusBynavn,
    DROP COLUMN ConventusTelefon,
    DROP COLUMN ConventusMobil,
    DROP COLUMN ConventusMail,
    DROP COLUMN ConventusFoedselsdag,
    DROP COLUMN Betaling,
    DROP COLUMN Sex,
    DROP COLUMN ConventusSex,
    DROP COLUMN ConvetusSvommeDato;

-- Mark the migrations above as applied, so the EF tooling sees the database as up to date.
INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20260406090130_InitialCreate',       '10.0.5'),
    ('20261016171338_MemberImportColumns', '10.0.13'),
    ('20261024165231_Admins',              '10.0.13'),
    ('20261029140533_RemoveKlubId',        '10.0.13');

-- 20261121152528_RenameTablesToEnglish: English table names. Columns, indexes and foreign keys keep their names
-- (foreign keys follow the renamed tables). A database that ran the script above before this section existed
-- only needs this section.
RENAME TABLE
    BaadKategorier    TO BoatCategories,
    BaadTyper         TO BoatTypes,
    BaadSvaerhed      TO BoatDifficulties,
    Baadliste         TO Boats,
    BaadReservationer TO BoatReservations,
    Destination       TO Destinations,
    Medlemmer         TO Rowers,
    Ture              TO Trips,
    Turdeltagere      TO TripParticipants,
    TilladelsesTyper  TO PermissionTypes,
    Tilladelser       TO Permissions;

INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20261121152528_RenameTablesToEnglish', '10.0.13');

-- 20261121171856_RenameRowerColumnsToEnglish: English column names on Rowers. Foreign key columns in other tables
-- keep their names; the foreign keys follow the renamed MemberNumber column.
ALTER TABLE Rowers
    RENAME COLUMN Medlemsnr            TO MemberNumber,
    RENAME COLUMN Fornavn              TO FirstName,
    RENAME COLUMN Efternavn            TO LastName,
    RENAME COLUMN Mail                 TO Email,
    RENAME COLUMN Brugernavn           TO Username,
    RENAME COLUMN Kodeord              TO Password,
    RENAME COLUMN Opdateret            TO UpdatedAt,
    RENAME COLUMN Oprettet             TO CreatedAt,
    RENAME COLUMN MedlemsStatus        TO MemberStatus,
    RENAME COLUMN Foedselsdag          TO BirthDate,
    RENAME COLUMN PrivatNiveau         TO PrivacyLevel,
    RENAME COLUMN MailModtagelseNiveau TO EmailOptInLevel,
    RENAME COLUMN Kommentar            TO Comment,
    RENAME COLUMN EPPLicensNummer      TO EppLicenseNumber,
    RENAME COLUMN EksternKilde         TO ExternalSource,
    RENAME COLUMN EksterntID           TO ExternalId,
    RENAME INDEX IDX_Medlemsnr               TO IDX_MemberNumber,
    RENAME INDEX IDX_EksternKilde_EksterntID TO IDX_ExternalSource_ExternalId;

INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20261121171856_RenameRowerColumnsToEnglish', '10.0.13');

-- 20261121174252_RenameTripColumnsToEnglish: English column and index names on Trips. Foreign key names and
-- TripParticipants.turID keep their names; the foreign keys follow the renamed columns.
ALTER TABLE Trips
    RENAME COLUMN turID           TO TripId,
    RENAME COLUMN baadID          TO BoatId,
    RENAME COLUMN antalKm         TO DistanceKm,
    RENAME COLUMN startTidspunkt  TO StartTime,
    RENAME COLUMN tilstand        TO State,
    RENAME COLUMN destination     TO DestinationText,
    RENAME COLUMN destinationsID  TO DestinationId,
    RENAME COLUMN afslutTidspunkt TO EndTime,
    RENAME COLUMN oprettetAf      TO CreatedByMemberNumber,
    RENAME INDEX baadID             TO IDX_BoatId,
    RENAME INDEX idx_destinationsID TO IDX_DestinationId,
    RENAME INDEX idx_starttid       TO IDX_StartTime,
    RENAME INDEX Ture_Km_IDX        TO IDX_DistanceKm;

INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20261121174252_RenameTripColumnsToEnglish', '10.0.13');

-- 20261121174908_RenameDestinationColumnsToEnglish: English column names on Destinations. The foreign key
-- fk_destinationsID on Trips keeps its name and follows the renamed column.
ALTER TABLE Destinations
    RENAME COLUMN destinationsID TO DestinationId,
    RENAME COLUMN navn           TO Name,
    RENAME COLUMN afstand        TO DistanceKm;

INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20261121174908_RenameDestinationColumnsToEnglish', '10.0.13');

-- 20261121175251_RenameReservationColumnsToEnglish: English column and index names on BoatReservations. The
-- foreign key BaadReservationer_BaadId_fk keeps its name and follows the renamed BoatId column.
ALTER TABLE BoatReservations
    RENAME COLUMN ReservationsId TO ReservationId,
    RENAME COLUMN BaadId         TO BoatId,
    RENAME COLUMN Start          TO StartTime,
    RENAME COLUMN Slut           TO EndTime,
    RENAME COLUMN Besked         TO Message,
    RENAME COLUMN Titel          TO Title,
    RENAME COLUMN Visning        TO Display,
    RENAME INDEX BaadReservation_BaadId TO IDX_BoatId;

INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20261121175251_RenameReservationColumnsToEnglish', '10.0.13');

-- 20261121180025_RenameBoatTypeAndParticipantColumnsToEnglish: English column and index names on BoatCategories,
-- BoatTypes, BoatDifficulties and TripParticipants. Foreign key names and the foreign key columns in Boats keep
-- their names; the foreign keys follow the renamed columns.
ALTER TABLE BoatCategories
    RENAME COLUMN baadKategoriID TO BoatCategoryId,
    RENAME COLUMN titel          TO Title,
    RENAME INDEX baadKategoriID TO IDX_BoatCategoryId;

ALTER TABLE BoatTypes
    RENAME COLUMN baadTypeID     TO BoatTypeId,
    RENAME COLUMN titel          TO Title,
    RENAME COLUMN beskrivelse    TO Description,
    RENAME COLUMN baadKategoriID TO BoatCategoryId,
    RENAME COLUMN raekkefoelge   TO SortOrder,
    RENAME INDEX baadTypeID     TO IDX_BoatTypeId,
    RENAME INDEX baadKategoriID TO IDX_BoatCategoryId;

ALTER TABLE BoatDifficulties
    RENAME COLUMN SvaerhedID  TO DifficultyId,
    RENAME COLUMN Titel       TO Title,
    RENAME COLUMN Eksempel    TO Example,
    RENAME COLUMN Beskrivelse TO Description,
    RENAME COLUMN BaadTypeID  TO BoatTypeId,
    RENAME INDEX idx_bs_BaadTypeID TO IDX_BoatTypeId;

ALTER TABLE TripParticipants
    RENAME COLUMN turdeltagerID TO TripParticipantId,
    RENAME COLUMN turID         TO TripId,
    RENAME COLUMN Medlemsnr     TO MemberNumber,
    RENAME INDEX turID            TO IDX_TripId,
    RENAME INDEX fk_Medlemsnr_idx TO IDX_MemberNumber;

INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20261121180025_RenameBoatTypeAndParticipantColumnsToEnglish', '10.0.13');

-- 20261121183021_RenameBoatColumnsToEnglish: English column and index names on Boats. Foreign key names
-- (fk_baadTypeID, fk_bl_SvaerhedID, fk_ejer) keep their names; the foreign keys follow the renamed columns.
ALTER TABLE Boats
    RENAME COLUMN baadID          TO BoatId,
    RENAME COLUMN antalPersoner   TO Seats,
    RENAME COLUMN navn            TO Name,
    RENAME COLUMN raekkeFolge     TO SortOrder,
    RENAME COLUMN baadTypeID      TO BoatTypeId,
    RENAME COLUMN tilstand        TO State,
    RENAME COLUMN styrmand        TO Coxswain,
    RENAME COLUMN besked          TO Message,
    RENAME COLUMN kommentar       TO Comment,
    RENAME COLUMN anskaffelsesAar TO AcquisitionYear,
    RENAME COLUMN levetid         TO LifetimeYears,
    RENAME COLUMN pris            TO Price,
    RENAME COLUMN leverandoer     TO Supplier,
    RENAME COLUMN producent       TO Manufacturer,
    RENAME COLUMN produkt         TO Product,
    RENAME COLUMN historik        TO History,
    RENAME COLUMN rettighed       TO Permission,
    RENAME COLUMN beskrivelse     TO Description,
    RENAME COLUMN MedlemsNr       TO OwnerMemberNumber,
    RENAME COLUMN minVaegt        TO MinWeightKg,
    RENAME COLUMN maxVaegt        TO MaxWeightKg,
    RENAME COLUMN placering       TO Location,
    RENAME COLUMN SvaerhedID      TO DifficultyId,
    RENAME COLUMN laengde         TO LengthM,
    RENAME INDEX baadID            TO IDX_BoatId,
    RENAME INDEX baadTypeID        TO IDX_BoatTypeId,
    RENAME INDEX fk_ejer_idx       TO IDX_OwnerMemberNumber,
    RENAME INDEX idx_bl_SvaerhedID TO IDX_DifficultyId;

INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20261121183021_RenameBoatColumnsToEnglish', '10.0.13');

-- 20261121183500_RenamePermissionColumnsToEnglish: English column and index names on PermissionTypes and
-- Permissions. Foreign key names (medlemsNr, Tilladelse_Type_fk) keep their names; the foreign keys follow the
-- renamed columns.
ALTER TABLE PermissionTypes
    RENAME COLUMN tilladelsesTypeID TO PermissionTypeId,
    RENAME COLUMN navn              TO Name,
    RENAME COLUMN ConventusGruppe   TO ExternalGroup;

ALTER TABLE Permissions
    RENAME COLUMN tilladelsesID     TO PermissionId,
    RENAME COLUMN tilladelsesTypeID TO PermissionTypeId,
    RENAME COLUMN Medlemsnr         TO MemberNumber,
    RENAME COLUMN Oprettet          TO CreatedAt,
    RENAME INDEX tilladelsesTypeID_idx TO IDX_PermissionTypeId,
    RENAME INDEX medlemsNr_idx         TO IDX_MemberNumber;

INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20261121183500_RenamePermissionColumnsToEnglish', '10.0.13');

-- 20261223133359_SystemLog: the table ILogger entries are written to (Docs/Concepts/Logging.md).
CREATE TABLE SystemLog (
    SystemLogId  bigint        NOT NULL AUTO_INCREMENT,
    CreatedAt    datetime      NOT NULL,
    Level        varchar(20)   NOT NULL,
    Category     varchar(256)  NOT NULL,
    EventId      int           NOT NULL,
    EventName    varchar(100)  NULL,
    MemberNumber bigint        NULL,
    Message      varchar(2000) NOT NULL,
    Exception    longtext      NULL,
    CONSTRAINT PK_SystemLog PRIMARY KEY (SystemLogId)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20261223133359_SystemLog', '10.0.13');

-- 20261223133733_DropSiteLog: SystemLog replaced SiteLog. This deletes the old log history.
DROP TABLE SiteLog;

INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES
    ('20261223133733_DropSiteLog', '10.0.13');
