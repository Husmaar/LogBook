using LogBook.Core.Enums;
using LogBook.Core.Logging;
using Microsoft.EntityFrameworkCore;

namespace LogBook.Core.Data
{
    public partial class LogBookContext : DbContext
    {
        public LogBookContext()
            : base(new DbContextOptionsBuilder<LogBookContext>().Options)
        {
        }

        public LogBookContext(string connectionString)
            : base(new DbContextOptionsBuilder<LogBookContext>().Options)
        {
            ConnectionString = connectionString;
        }

        public LogBookContext(DbContextOptions<LogBookContext> options)
            : base(options)
        {
        }

        public string? ConnectionString { get; }

        public virtual DbSet<BoatCategories> BoatCategories { get; set; }
        public virtual DbSet<Boats> Boats { get; set; }
        public virtual DbSet<BoatReservations> BoatReservations { get; set; }
        public virtual DbSet<BoatDifficulties> BoatDifficulties { get; set; }
        public virtual DbSet<BoatTypes> BoatTypes { get; set; }
        public virtual DbSet<Destinations> Destinations { get; set; }
        public virtual DbSet<Rowers> Rowers { get; set; }
        public virtual DbSet<SystemLog> SystemLog { get; set; }
        public virtual DbSet<Trips> Trips { get; set; }
        public virtual DbSet<TripParticipants> TripParticipants { get; set; }
        public virtual DbSet<Permissions> Permissions { get; set; }
        public virtual DbSet<PermissionTypes> PermissionTypes { get; set; }
        public virtual DbSet<Admins> Admins { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<BoatCategories>(entity =>
            {
                entity.ToTable("BoatCategories");

                entity.HasKey(e => e.BoatCategoryId);

                entity.Property(e => e.BoatCategoryId)
                    .HasColumnName("BoatCategoryId")
                    .ValueGeneratedNever();

                entity.Property(e => e.Title)
                    .HasColumnName("Title")
                    .HasMaxLength(50);
            });

            modelBuilder.Entity<BoatTypes>(entity =>
            {
                entity.ToTable("BoatTypes");

                entity.HasKey(e => e.BoatTypeId);

                entity.Property(e => e.BoatTypeId)
                    .HasColumnName("BoatTypeId")
                    .ValueGeneratedNever();

                entity.Property(e => e.Title)
                    .HasColumnName("Title")
                    .HasMaxLength(50);

                entity.Property(e => e.Description)
                    .HasColumnName("Description")
                    .HasMaxLength(255);

                entity.Property(e => e.BoatCategoryId)
                    .HasColumnName("BoatCategoryId")
                    .HasDefaultValue(1L);

                entity.Property(e => e.SortOrder)
                    .HasColumnName("SortOrder")
                    .HasDefaultValue(0);

                entity.HasIndex(e => e.BoatCategoryId)
                    .HasDatabaseName("IDX_BoatCategoryId");

                entity.HasOne(e => e.BoatCategories)
                    .WithMany(e => e.BoatTypes)
                    .HasForeignKey(e => e.BoatCategoryId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_baadKategoriID");
            });

            modelBuilder.Entity<BoatDifficulties>(entity =>
            {
                entity.ToTable("BoatDifficulties");

                entity.HasKey(e => e.DifficultyId);

                entity.Property(e => e.DifficultyId)
                    .HasColumnName("DifficultyId")
                    .ValueGeneratedNever();

                entity.Property(e => e.Title)
                    .HasColumnName("Title")
                    .HasMaxLength(45);

                entity.Property(e => e.Example)
                    .HasColumnName("Example")
                    .HasMaxLength(45);

                entity.Property(e => e.Description)
                    .HasColumnName("Description")
                    .HasMaxLength(255);

                entity.Property(e => e.BoatTypeId)
                    .HasColumnName("BoatTypeId")
                    .HasDefaultValue(0L);

                entity.HasIndex(e => e.BoatTypeId)
                    .HasDatabaseName("IDX_BoatTypeId");

                entity.HasOne(e => e.BoatTypes)
                    .WithMany(e => e.BoatDifficulties)
                    .HasForeignKey(e => e.BoatTypeId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_bs_BaadTypeID");
            });

            modelBuilder.Entity<Rowers>(entity =>
            {
                entity.ToTable("Rowers");

                entity.HasKey(e => e.MemberNumber);

                entity.Property(e => e.MemberNumber)
                    .HasColumnName("MemberNumber")
                    .HasDefaultValue(0L)
                    .ValueGeneratedNever();

                entity.Property(e => e.FirstName)
                    .HasColumnName("FirstName")
                    .HasMaxLength(100)
                    .IsRequired()
                    .HasDefaultValue(string.Empty);

                entity.Property(e => e.LastName)
                    .HasColumnName("LastName")
                    .HasMaxLength(50)
                    .IsRequired()
                    .HasDefaultValue(string.Empty);

                entity.Property(e => e.Email)
                    .HasColumnName("Email")
                    .HasMaxLength(50);

                entity.Property(e => e.Username)
                    .HasColumnName("Username")
                    .HasMaxLength(45);

                entity.Property(e => e.Password)
                    .HasColumnName("Password")
                    .HasMaxLength(45);

                entity.Property(e => e.UpdatedAt)
                    .HasColumnName("UpdatedAt")
                    .HasColumnType("datetime");

                entity.Property(e => e.CreatedAt)
                    .HasColumnName("CreatedAt")
                    .HasColumnType("datetime");

                entity.Property(e => e.MemberStatus)
                    .HasColumnName("MemberStatus")
                    .HasConversion<int>()
                    .HasDefaultValue(MedlemsStatus.Medlem);

                entity.Property(e => e.BirthDate)
                    .HasColumnName("BirthDate")
                    .HasColumnType("datetime");

                entity.Property(e => e.PrivacyLevel)
                    .HasColumnName("PrivacyLevel")
                    .HasConversion<int>()
                    .HasDefaultValue(PrivatlivsNiveau.SkjulAlt);

                entity.Property(e => e.EmailOptInLevel)
                    .HasColumnName("EmailOptInLevel")
                    .HasConversion<int>()
                    .HasDefaultValue(1);

                entity.Property(e => e.Comment)
                    .HasColumnName("Comment")
                    .HasColumnType("nvarchar(max)");

                entity.Property(e => e.EppLicenseNumber)
                    .HasColumnName("EppLicenseNumber")
                    .HasMaxLength(45);

                // Nearly every kiosk query asks for current members only. The index also tells the query planner how
                // many rowers that is, which keeps the ranking in api/medlemmer off a member-by-member plan.
                entity.HasIndex(e => e.MemberStatus)
                    .HasDatabaseName("IDX_MemberStatus");

                entity.Property(e => e.ExternalSource)
                    .HasColumnName("ExternalSource")
                    .HasMaxLength(45);

                entity.Property(e => e.ExternalId)
                    .HasColumnName("ExternalId")
                    .HasMaxLength(100);

                // Not unique: SQL Server treats NULLs as equal in unique indexes and filtered indexes are not
                // portable to MySQL. The import itself rejects duplicate external ids.
                entity.HasIndex(e => new { e.ExternalSource, e.ExternalId })
                    .HasDatabaseName("IDX_ExternalSource_ExternalId");

                // Login columns (Docs/Concepts/Authorization.md, section 7).
                entity.Property(e => e.PasswordHash)
                    .HasColumnName("PasswordHash")
                    .HasMaxLength(200);

                entity.Property(e => e.PasswordSetAt)
                    .HasColumnName("PasswordSetAt")
                    .HasColumnType("datetime");

                entity.Property(e => e.ExternalLoginId)
                    .HasColumnName("ExternalLoginId")
                    .HasMaxLength(200);

                entity.Property(e => e.FailedLoginAttempts)
                    .HasColumnName("FailedLoginAttempts")
                    .HasDefaultValue(0);

                entity.Property(e => e.LockedOutUntil)
                    .HasColumnName("LockedOutUntil")
                    .HasColumnType("datetime");

                entity.Property(e => e.LastLoginAt)
                    .HasColumnName("LastLoginAt")
                    .HasColumnType("datetime");

                // Not unique for the same reason as IDX_ExternalSource_ExternalId; the OIDC mapper binds an id once.
                entity.HasIndex(e => e.ExternalLoginId)
                    .HasDatabaseName("IDX_ExternalLoginId");
            });

            modelBuilder.Entity<Admins>(entity =>
            {
                entity.ToTable("Admins");

                entity.HasKey(e => e.AdminId);

                entity.Property(e => e.AdminId)
                    .HasColumnName("AdminId")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.MemberNumber)
                    .HasColumnName("MemberNumber");

                entity.Property(e => e.CreatedAt)
                    .HasColumnName("CreatedAt")
                    .HasColumnType("datetime");

                entity.Property(e => e.CreatedBy)
                    .HasColumnName("CreatedBy")
                    .HasMaxLength(100)
                    .IsRequired();

                entity.HasIndex(e => e.MemberNumber)
                    .IsUnique()
                    .HasDatabaseName("UX_Admins_MemberNumber");

                entity.HasOne(e => e.Member)
                    .WithOne(e => e.Admin)
                    .HasForeignKey<Admins>(e => e.MemberNumber)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_Admins_MemberNumber");
            });

            modelBuilder.Entity<Boats>(entity =>
            {
                entity.ToTable("Boats");

                entity.HasKey(e => e.BoatId);

                entity.Property(e => e.BoatId)
                    .HasColumnName("BoatId")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.Seats)
                    .HasColumnName("Seats")
                    .HasDefaultValue(0L);

                entity.Property(e => e.Name)
                    .HasColumnName("Name")
                    .HasMaxLength(50);

                entity.Property(e => e.SortOrder)
                    .HasColumnName("SortOrder")
                    .HasDefaultValue(0L);

                entity.Property(e => e.BoatTypeId)
                    .HasColumnName("BoatTypeId")
                    .HasDefaultValue(1L);

                entity.Property(e => e.State)
                    .HasColumnName("State")
                    .HasConversion<int>()
                    .HasDefaultValue(BaadTilstand.Ukendt);

                entity.Property(e => e.Coxswain)
                    .HasColumnName("Coxswain")
                    .HasDefaultValue(0);

                entity.Property(e => e.Message)
                    .HasColumnName("Message")
                    .HasMaxLength(255);

                entity.Property(e => e.Comment)
                    .HasColumnName("Comment")
                    .HasColumnType("nvarchar(max)");

                entity.Property(e => e.AcquisitionYear)
                    .HasColumnName("AcquisitionYear");

                entity.Property(e => e.LifetimeYears)
                    .HasColumnName("LifetimeYears");

                entity.Property(e => e.Price)
                    .HasColumnName("Price")
                    .HasPrecision(10, 2);

                entity.Property(e => e.Supplier)
                    .HasColumnName("Supplier")
                    .HasMaxLength(255);

                entity.Property(e => e.Manufacturer)
                    .HasColumnName("Manufacturer")
                    .HasMaxLength(255);

                entity.Property(e => e.Product)
                    .HasColumnName("Product")
                    .HasMaxLength(255);

                entity.Property(e => e.History)
                    .HasColumnName("History")
                    .HasColumnType("nvarchar(max)");

                entity.Property(e => e.Permission)
                    .HasColumnName("Permission")
                    .HasDefaultValue(1);

                entity.Property(e => e.Description)
                    .HasColumnName("Description")
                    .HasColumnType("nvarchar(max)");

                entity.Property(e => e.DifficultyId)
                    .HasColumnName("DifficultyId");

                entity.Property(e => e.OwnerMemberNumber)
                    .HasColumnName("OwnerMemberNumber")
                    .HasDefaultValue(985814L);

                entity.Property(e => e.MinWeightKg)
                    .HasColumnName("MinWeightKg");

                entity.Property(e => e.MaxWeightKg)
                    .HasColumnName("MaxWeightKg");

                entity.Property(e => e.Location)
                    .HasColumnName("Location")
                    .HasMaxLength(45);

                entity.Property(e => e.LengthM)
                    .HasColumnName("LengthM")
                    .HasDefaultValue(5.25f);

                entity.HasIndex(e => e.BoatTypeId)
                    .HasDatabaseName("IDX_BoatTypeId");

                entity.HasIndex(e => e.OwnerMemberNumber)
                    .HasDatabaseName("IDX_OwnerMemberNumber");

                entity.HasIndex(e => e.DifficultyId)
                    .HasDatabaseName("IDX_DifficultyId");

                entity.HasOne(e => e.BoatTypes)
                    .WithMany(e => e.Boats)
                    .HasForeignKey(e => e.BoatTypeId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_baadTypeID");

                entity.HasOne(e => e.BoatDifficulties)
                    .WithMany(e => e.Boats)
                    .HasForeignKey(e => e.DifficultyId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_bl_SvaerhedID");

                entity.HasOne(e => e.Rowers)
                    .WithMany(e => e.Boats)
                    .HasForeignKey(e => e.OwnerMemberNumber)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_ejer");
            });

            modelBuilder.Entity<BoatReservations>(entity =>
            {
                entity.ToTable("BoatReservations");

                entity.HasKey(e => e.ReservationId);

                entity.Property(e => e.ReservationId)
                    .HasColumnName("ReservationId")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.BoatId)
                    .HasColumnName("BoatId");

                entity.Property(e => e.StartTime)
                    .HasColumnName("StartTime")
                    .HasColumnType("datetime");

                entity.Property(e => e.EndTime)
                    .HasColumnName("EndTime")
                    .HasColumnType("datetime");

                entity.Property(e => e.Message)
                    .HasColumnName("Message")
                    .HasColumnType("nvarchar(max)");

                entity.Property(e => e.Title)
                    .HasColumnName("Title")
                    .HasMaxLength(255);

                entity.Property(e => e.Display)
                    .HasColumnName("Display")
                    .HasDefaultValue(1);

                entity.HasIndex(e => e.BoatId)
                    .HasDatabaseName("IDX_BoatId");

                entity.HasOne(e => e.Boats)
                    .WithMany(e => e.BoatReservations)
                    .HasForeignKey(e => e.BoatId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("BaadReservationer_BaadId_fk");
            });

            modelBuilder.Entity<Destinations>(entity =>
            {
                entity.ToTable("Destinations");

                entity.HasKey(e => e.DestinationId);

                entity.Property(e => e.DestinationId)
                    .HasColumnName("DestinationId")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.Name)
                    .HasColumnName("Name")
                    .HasMaxLength(255)
                    .IsRequired();

                entity.Property(e => e.DistanceKm)
                    .HasColumnName("DistanceKm");
            });

            modelBuilder.Entity<Trips>(entity =>
            {
                entity.ToTable("Trips");

                entity.HasKey(e => e.TripId);

                entity.Property(e => e.TripId)
                    .HasColumnName("TripId")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.BoatId)
                    .HasColumnName("BoatId")
                    .HasDefaultValue(0L);

                entity.Property(e => e.DistanceKm)
                    .HasColumnName("DistanceKm")
                    .HasDefaultValue(0L);

                entity.Property(e => e.StartTime)
                    .HasColumnName("StartTime")
                    .HasColumnType("datetime");

                entity.Property(e => e.State)
                    .HasColumnName("State")
                    .HasConversion<int>()
                    .HasDefaultValue(TurTilstand.Afsluttet);

                entity.Property(e => e.DestinationText)
                    .HasColumnName("DestinationText")
                    .HasMaxLength(255);

                entity.Property(e => e.DestinationId)
                    .HasColumnName("DestinationId")
                    .HasDefaultValue(-1L);

                entity.Property(e => e.EndTime)
                    .HasColumnName("EndTime")
                    .HasColumnType("datetime");

                entity.Property(e => e.CreatedByMemberNumber)
                    .HasColumnName("CreatedByMemberNumber")
                    .HasDefaultValue(985814L);

                entity.HasIndex(e => e.BoatId)
                    .HasDatabaseName("IDX_BoatId");

                entity.HasIndex(e => e.DestinationId)
                    .HasDatabaseName("IDX_DestinationId");

                entity.HasIndex(e => e.StartTime)
                    .HasDatabaseName("IDX_StartTime");

                // Trips under way (the websocket's list) and completed trips in a period (the statistics API).
                entity.HasIndex(e => new { e.State, e.StartTime })
                    .HasDatabaseName("IDX_State_StartTime");

                entity.HasIndex(e => e.DistanceKm)
                    .HasDatabaseName("IDX_DistanceKm");

                entity.HasOne(e => e.Boats)
                    .WithMany(e => e.Trips)
                    .HasForeignKey(e => e.BoatId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_baadID");

                entity.HasOne(e => e.Destinations)
                    .WithMany(e => e.Trips)
                    .HasForeignKey(e => e.DestinationId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_destinationsID");
            });

            modelBuilder.Entity<TripParticipants>(entity =>
            {
                entity.ToTable("TripParticipants");

                entity.HasKey(e => e.TripParticipantId);

                entity.Property(e => e.TripParticipantId)
                    .HasColumnName("TripParticipantId")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.TripId)
                    .HasColumnName("TripId")
                    .HasDefaultValue(0L);

                entity.Property(e => e.MemberNumber)
                    .HasColumnName("MemberNumber")
                    .HasDefaultValue(0L);

                // Both directions cover the join between trips and rowers, so it never reads the table itself.
                entity.HasIndex(e => new { e.TripId, e.MemberNumber })
                    .HasDatabaseName("IDX_TripId_MemberNumber");

                entity.HasIndex(e => new { e.MemberNumber, e.TripId })
                    .HasDatabaseName("IDX_MemberNumber_TripId");

                entity.HasOne(e => e.Rowers)
                    .WithMany(e => e.TripParticipants)
                    .HasForeignKey(e => e.MemberNumber)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_Medlemsnr");

                entity.HasOne(e => e.Trips)
                    .WithMany(e => e.TripParticipants)
                    .HasForeignKey(e => e.TripId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("fk_TurID");
            });

            modelBuilder.Entity<SystemLog>(entity =>
            {
                entity.ToTable("SystemLog");

                entity.HasKey(e => e.SystemLogId);

                entity.Property(e => e.SystemLogId)
                    .HasColumnName("SystemLogId")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.CreatedAt)
                    .HasColumnName("CreatedAt")
                    .HasColumnType("datetime");

                entity.Property(e => e.Level)
                    .HasColumnName("Level")
                    .HasConversion<string>()
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(e => e.Category)
                    .HasColumnName("Category")
                    .HasMaxLength(SystemLogLoggerProvider.MaxCategoryLength)
                    .IsRequired();

                entity.Property(e => e.EventId)
                    .HasColumnName("EventId");

                entity.Property(e => e.EventName)
                    .HasColumnName("EventName")
                    .HasMaxLength(SystemLogLoggerProvider.MaxEventNameLength);

                entity.Property(e => e.MemberNumber)
                    .HasColumnName("MemberNumber");

                entity.Property(e => e.Message)
                    .HasColumnName("Message")
                    .HasMaxLength(SystemLogLoggerProvider.MaxMessageLength)
                    .IsRequired();

                entity.Property(e => e.Exception)
                    .HasColumnName("Exception");

                // The log viewer's event filter and "last import" on the import page.
                entity.HasIndex(e => e.EventName)
                    .HasDatabaseName("IDX_EventName");
            });

            modelBuilder.Entity<PermissionTypes>(entity =>
            {
                entity.ToTable("PermissionTypes");

                entity.HasKey(e => e.PermissionTypeId);

                entity.Property(e => e.PermissionTypeId)
                    .HasColumnName("PermissionTypeId")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.Name)
                    .HasColumnName("Name")
                    .HasMaxLength(45);

                entity.Property(e => e.ExternalGroup)
                    .HasColumnName("ExternalGroup")
                    .HasMaxLength(255);
            });

            modelBuilder.Entity<Permissions>(entity =>
            {
                entity.ToTable("Permissions");

                entity.HasKey(e => e.PermissionId);

                entity.Property(e => e.PermissionId)
                    .HasColumnName("PermissionId")
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.PermissionTypeId)
                    .HasColumnName("PermissionTypeId");

                entity.Property(e => e.MemberNumber)
                    .HasColumnName("MemberNumber");

                entity.Property(e => e.CreatedAt)
                    .HasColumnName("CreatedAt")
                    .HasColumnType("datetime")
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");

                entity.HasIndex(e => e.PermissionTypeId)
                    .HasDatabaseName("IDX_PermissionTypeId");

                entity.HasIndex(e => e.MemberNumber)
                    .HasDatabaseName("IDX_MemberNumber");

                entity.HasOne(e => e.Rowers)
                    .WithMany(e => e.Permissions)
                    .HasForeignKey(e => e.MemberNumber)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("medlemsNr");

                entity.HasOne(e => e.PermissionTypes)
                    .WithMany(e => e.Permissions)
                    .HasForeignKey(e => e.PermissionTypeId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("Tilladelse_Type_fk");
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}
