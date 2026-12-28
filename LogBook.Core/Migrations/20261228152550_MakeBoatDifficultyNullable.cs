using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LogBook.Core.Migrations
{
    /// <inheritdoc />
    public partial class MakeBoatDifficultyNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "DifficultyId",
                table: "Boats",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldDefaultValue: 0L);

            // 0 was the default and stood for "no difficulty"; that is NULL from now on.
            migrationBuilder.Sql("UPDATE Boats SET DifficultyId = NULL WHERE DifficultyId = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "DifficultyId",
                table: "Boats",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);
        }
    }
}
