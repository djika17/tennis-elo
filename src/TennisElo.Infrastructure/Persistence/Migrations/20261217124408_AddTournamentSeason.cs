using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TennisElo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentSeason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Season",
                table: "Tournaments",
                type: "integer",
                nullable: true);

            // Existing rows: the first four characters of a tournament id are always the season.
            migrationBuilder.Sql("""UPDATE "Tournaments" SET "Season" = CAST(LEFT("Id", 4) AS integer);""");

            migrationBuilder.AlterColumn<int>(
                name: "Season",
                table: "Tournaments",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Season",
                table: "Tournaments");
        }
    }
}
