using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TennisElo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPeakRatings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "PeakRating",
                table: "PlayerSurfaceRatings",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PeakTournamentDate",
                table: "PlayerSurfaceRatings",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "PeakRating",
                table: "PlayerRatings",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PeakTournamentDate",
                table: "PlayerRatings",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PeakRating",
                table: "PlayerSurfaceRatings");

            migrationBuilder.DropColumn(
                name: "PeakTournamentDate",
                table: "PlayerSurfaceRatings");

            migrationBuilder.DropColumn(
                name: "PeakRating",
                table: "PlayerRatings");

            migrationBuilder.DropColumn(
                name: "PeakTournamentDate",
                table: "PlayerRatings");
        }
    }
}
