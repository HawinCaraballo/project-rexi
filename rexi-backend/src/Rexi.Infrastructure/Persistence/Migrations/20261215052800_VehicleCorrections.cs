using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class VehicleCorrections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "authorized_plate",
                schema: "vehicles",
                table: "vehicles",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "corrected_at",
                schema: "vehicles",
                table: "vehicles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "corrected_reason",
                schema: "vehicles",
                table: "vehicles",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "authorized_plate",
                schema: "vehicles",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "corrected_at",
                schema: "vehicles",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "corrected_reason",
                schema: "vehicles",
                table: "vehicles");
        }
    }
}
