using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LogBook.Core.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BoatCategories",
                columns: table => new
                {
                    BoatCategoryId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoatCategories", x => x.BoatCategoryId);
                });

            migrationBuilder.CreateTable(
                name: "Destinations",
                columns: table => new
                {
                    DestinationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    DistanceKm = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Destinations", x => x.DestinationId);
                });

            migrationBuilder.CreateTable(
                name: "PermissionTypes",
                columns: table => new
                {
                    PermissionTypeId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    ExternalGroup = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionTypes", x => x.PermissionTypeId);
                });

            migrationBuilder.CreateTable(
                name: "Rowers",
                columns: table => new
                {
                    MemberNumber = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, defaultValue: ""),
                    LastName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: ""),
                    Email = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Username = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    Password = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    MemberStatus = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BirthDate = table.Column<DateTime>(type: "datetime", nullable: true),
                    PrivacyLevel = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    EmailOptInLevel = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Comment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EppLicenseNumber = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    ExternalSource = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    ExternalId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PasswordHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PasswordSetAt = table.Column<DateTime>(type: "datetime", nullable: true),
                    ExternalLoginId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FailedLoginAttempts = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    LockedOutUntil = table.Column<DateTime>(type: "datetime", nullable: true),
                    LastLoginAt = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rowers", x => x.MemberNumber);
                });

            migrationBuilder.CreateTable(
                name: "SystemLog",
                columns: table => new
                {
                    SystemLogId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    Level = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    EventId = table.Column<int>(type: "int", nullable: false),
                    EventName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MemberNumber = table.Column<long>(type: "bigint", nullable: true),
                    Message = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Exception = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemLog", x => x.SystemLogId);
                });

            migrationBuilder.CreateTable(
                name: "BoatTypes",
                columns: table => new
                {
                    BoatTypeId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    BoatCategoryId = table.Column<long>(type: "bigint", nullable: true, defaultValue: 1L),
                    SortOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoatTypes", x => x.BoatTypeId);
                    table.ForeignKey(
                        name: "fk_baadKategoriID",
                        column: x => x.BoatCategoryId,
                        principalTable: "BoatCategories",
                        principalColumn: "BoatCategoryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Admins",
                columns: table => new
                {
                    AdminId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberNumber = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Admins", x => x.AdminId);
                    table.ForeignKey(
                        name: "fk_Admins_MemberNumber",
                        column: x => x.MemberNumber,
                        principalTable: "Rowers",
                        principalColumn: "MemberNumber",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Permissions",
                columns: table => new
                {
                    PermissionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PermissionTypeId = table.Column<long>(type: "bigint", nullable: false),
                    MemberNumber = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permissions", x => x.PermissionId);
                    table.ForeignKey(
                        name: "Tilladelse_Type_fk",
                        column: x => x.PermissionTypeId,
                        principalTable: "PermissionTypes",
                        principalColumn: "PermissionTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "medlemsNr",
                        column: x => x.MemberNumber,
                        principalTable: "Rowers",
                        principalColumn: "MemberNumber",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BoatDifficulties",
                columns: table => new
                {
                    DifficultyId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    Example = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    BoatTypeId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoatDifficulties", x => x.DifficultyId);
                    table.ForeignKey(
                        name: "fk_bs_BaadTypeID",
                        column: x => x.BoatTypeId,
                        principalTable: "BoatTypes",
                        principalColumn: "BoatTypeId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Boats",
                columns: table => new
                {
                    BoatId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Seats = table.Column<long>(type: "bigint", nullable: true, defaultValue: 0L),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SortOrder = table.Column<long>(type: "bigint", nullable: true, defaultValue: 0L),
                    BoatTypeId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L),
                    State = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Coxswain = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Message = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Comment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AcquisitionYear = table.Column<int>(type: "int", nullable: true),
                    LifetimeYears = table.Column<int>(type: "int", nullable: true),
                    Price = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Supplier = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Manufacturer = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Product = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    History = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Permission = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OwnerMemberNumber = table.Column<long>(type: "bigint", nullable: false, defaultValue: 985814L),
                    MinWeightKg = table.Column<int>(type: "int", nullable: true),
                    MaxWeightKg = table.Column<int>(type: "int", nullable: true),
                    Location = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    DifficultyId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    LengthM = table.Column<float>(type: "real", nullable: true, defaultValue: 5.25f)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Boats", x => x.BoatId);
                    table.ForeignKey(
                        name: "fk_baadTypeID",
                        column: x => x.BoatTypeId,
                        principalTable: "BoatTypes",
                        principalColumn: "BoatTypeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_bl_SvaerhedID",
                        column: x => x.DifficultyId,
                        principalTable: "BoatDifficulties",
                        principalColumn: "DifficultyId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_ejer",
                        column: x => x.OwnerMemberNumber,
                        principalTable: "Rowers",
                        principalColumn: "MemberNumber",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BoatReservations",
                columns: table => new
                {
                    ReservationId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BoatId = table.Column<long>(type: "bigint", nullable: false),
                    StartTime = table.Column<DateTime>(type: "datetime", nullable: false),
                    EndTime = table.Column<DateTime>(type: "datetime", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Display = table.Column<int>(type: "int", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoatReservations", x => x.ReservationId);
                    table.ForeignKey(
                        name: "BaadReservationer_BaadId_fk",
                        column: x => x.BoatId,
                        principalTable: "Boats",
                        principalColumn: "BoatId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Trips",
                columns: table => new
                {
                    TripId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BoatId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    DistanceKm = table.Column<long>(type: "bigint", nullable: true, defaultValue: 0L),
                    StartTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    State = table.Column<int>(type: "int", nullable: false, defaultValue: 2),
                    DestinationText = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    DestinationId = table.Column<long>(type: "bigint", nullable: true, defaultValue: -1L),
                    EndTime = table.Column<DateTime>(type: "datetime", nullable: true),
                    CreatedByMemberNumber = table.Column<long>(type: "bigint", nullable: true, defaultValue: 985814L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Trips", x => x.TripId);
                    table.ForeignKey(
                        name: "fk_baadID",
                        column: x => x.BoatId,
                        principalTable: "Boats",
                        principalColumn: "BoatId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_destinationsID",
                        column: x => x.DestinationId,
                        principalTable: "Destinations",
                        principalColumn: "DestinationId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TripParticipants",
                columns: table => new
                {
                    TripParticipantId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TripId = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    MemberNumber = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TripParticipants", x => x.TripParticipantId);
                    table.ForeignKey(
                        name: "fk_Medlemsnr",
                        column: x => x.MemberNumber,
                        principalTable: "Rowers",
                        principalColumn: "MemberNumber",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_TurID",
                        column: x => x.TripId,
                        principalTable: "Trips",
                        principalColumn: "TripId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_Admins_MemberNumber",
                table: "Admins",
                column: "MemberNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IDX_BoatCategoryId",
                table: "BoatCategories",
                column: "BoatCategoryId");

            migrationBuilder.CreateIndex(
                name: "IDX_BoatTypeId",
                table: "BoatDifficulties",
                column: "BoatTypeId");

            migrationBuilder.CreateIndex(
                name: "IDX_BoatId",
                table: "BoatReservations",
                column: "BoatId");

            migrationBuilder.CreateIndex(
                name: "IDX_BoatId",
                table: "Boats",
                column: "BoatId");

            migrationBuilder.CreateIndex(
                name: "IDX_BoatTypeId",
                table: "Boats",
                column: "BoatTypeId");

            migrationBuilder.CreateIndex(
                name: "IDX_DifficultyId",
                table: "Boats",
                column: "DifficultyId");

            migrationBuilder.CreateIndex(
                name: "IDX_OwnerMemberNumber",
                table: "Boats",
                column: "OwnerMemberNumber");

            migrationBuilder.CreateIndex(
                name: "IDX_BoatCategoryId",
                table: "BoatTypes",
                column: "BoatCategoryId");

            migrationBuilder.CreateIndex(
                name: "IDX_BoatTypeId",
                table: "BoatTypes",
                column: "BoatTypeId");

            migrationBuilder.CreateIndex(
                name: "IDX_MemberNumber",
                table: "Permissions",
                column: "MemberNumber");

            migrationBuilder.CreateIndex(
                name: "IDX_PermissionTypeId",
                table: "Permissions",
                column: "PermissionTypeId");

            migrationBuilder.CreateIndex(
                name: "IDX_ExternalLoginId",
                table: "Rowers",
                column: "ExternalLoginId");

            migrationBuilder.CreateIndex(
                name: "IDX_ExternalSource_ExternalId",
                table: "Rowers",
                columns: new[] { "ExternalSource", "ExternalId" });

            migrationBuilder.CreateIndex(
                name: "IDX_MemberNumber",
                table: "Rowers",
                column: "MemberNumber");

            migrationBuilder.CreateIndex(
                name: "IDX_MemberNumber",
                table: "TripParticipants",
                column: "MemberNumber");

            migrationBuilder.CreateIndex(
                name: "IDX_TripId",
                table: "TripParticipants",
                column: "TripId");

            migrationBuilder.CreateIndex(
                name: "IDX_BoatId",
                table: "Trips",
                column: "BoatId");

            migrationBuilder.CreateIndex(
                name: "IDX_DestinationId",
                table: "Trips",
                column: "DestinationId");

            migrationBuilder.CreateIndex(
                name: "IDX_DistanceKm",
                table: "Trips",
                column: "DistanceKm");

            migrationBuilder.CreateIndex(
                name: "IDX_StartTime",
                table: "Trips",
                column: "StartTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Admins");

            migrationBuilder.DropTable(
                name: "BoatReservations");

            migrationBuilder.DropTable(
                name: "Permissions");

            migrationBuilder.DropTable(
                name: "SystemLog");

            migrationBuilder.DropTable(
                name: "TripParticipants");

            migrationBuilder.DropTable(
                name: "PermissionTypes");

            migrationBuilder.DropTable(
                name: "Trips");

            migrationBuilder.DropTable(
                name: "Boats");

            migrationBuilder.DropTable(
                name: "Destinations");

            migrationBuilder.DropTable(
                name: "BoatDifficulties");

            migrationBuilder.DropTable(
                name: "Rowers");

            migrationBuilder.DropTable(
                name: "BoatTypes");

            migrationBuilder.DropTable(
                name: "BoatCategories");
        }
    }
}
