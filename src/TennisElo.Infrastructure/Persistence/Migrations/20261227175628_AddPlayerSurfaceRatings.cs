using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TennisElo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayerSurfaceRatings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlayerSurfaceRatings",
                columns: table => new
                {
                    PlayerId = table.Column<int>(type: "integer", nullable: false),
                    Surface = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Rating = table.Column<double>(type: "double precision", nullable: false),
                    MatchesPlayed = table.Column<int>(type: "integer", nullable: false),
                    LastTournamentDate = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerSurfaceRatings", x => new { x.PlayerId, x.Surface });
                    table.ForeignKey(
                        name: "FK_PlayerSurfaceRatings_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlayerSurfaceRatings");
        }
    }
}
