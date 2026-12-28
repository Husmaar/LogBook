using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LogBook.Core.Migrations;

/// <inheritdoc />
public partial class _20261228160754_ImprovePerformanceIndexes : Migration
{
    // New indexes are created before old ones are dropped: MySQL refuses to drop an index that a foreign key needs
    // (TripParticipants.TripId and .MemberNumber) until another index starts with the same column.

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IDX_State_StartTime",
            table: "Trips",
            columns: new[] { "State", "StartTime" });

        migrationBuilder.CreateIndex(
            name: "IDX_MemberNumber_TripId",
            table: "TripParticipants",
            columns: new[] { "MemberNumber", "TripId" });

        migrationBuilder.CreateIndex(
            name: "IDX_TripId_MemberNumber",
            table: "TripParticipants",
            columns: new[] { "TripId", "MemberNumber" });

        migrationBuilder.CreateIndex(
            name: "IDX_EventName",
            table: "SystemLog",
            column: "EventName");

        migrationBuilder.CreateIndex(
            name: "IDX_MemberStatus",
            table: "Rowers",
            column: "MemberStatus");

        // Covered by the two composite indexes above.
        migrationBuilder.DropIndex(
            name: "IDX_MemberNumber",
            table: "TripParticipants");

        migrationBuilder.DropIndex(
            name: "IDX_TripId",
            table: "TripParticipants");

        // Duplicates of the primary key.
        migrationBuilder.DropIndex(
            name: "IDX_MemberNumber",
            table: "Rowers");

        migrationBuilder.DropIndex(
            name: "IDX_BoatTypeId",
            table: "BoatTypes");

        migrationBuilder.DropIndex(
            name: "IDX_BoatId",
            table: "Boats");

        migrationBuilder.DropIndex(
            name: "IDX_BoatCategoryId",
            table: "BoatCategories");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IDX_MemberNumber",
            table: "TripParticipants",
            column: "MemberNumber");

        migrationBuilder.CreateIndex(
            name: "IDX_TripId",
            table: "TripParticipants",
            column: "TripId");

        migrationBuilder.CreateIndex(
            name: "IDX_MemberNumber",
            table: "Rowers",
            column: "MemberNumber");

        migrationBuilder.CreateIndex(
            name: "IDX_BoatTypeId",
            table: "BoatTypes",
            column: "BoatTypeId");

        migrationBuilder.CreateIndex(
            name: "IDX_BoatId",
            table: "Boats",
            column: "BoatId");

        migrationBuilder.CreateIndex(
            name: "IDX_BoatCategoryId",
            table: "BoatCategories",
            column: "BoatCategoryId");

        migrationBuilder.DropIndex(
            name: "IDX_State_StartTime",
            table: "Trips");

        migrationBuilder.DropIndex(
            name: "IDX_MemberNumber_TripId",
            table: "TripParticipants");

        migrationBuilder.DropIndex(
            name: "IDX_TripId_MemberNumber",
            table: "TripParticipants");

        migrationBuilder.DropIndex(
            name: "IDX_EventName",
            table: "SystemLog");

        migrationBuilder.DropIndex(
            name: "IDX_MemberStatus",
            table: "Rowers");
    }
}
