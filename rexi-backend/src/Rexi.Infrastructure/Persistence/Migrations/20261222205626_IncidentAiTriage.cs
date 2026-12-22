using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IncidentAiTriage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "triage_attempts",
                schema: "incidents",
                table: "incidents",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "triage_retry_at",
                schema: "incidents",
                table: "incidents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_incidents_triage_retry_at",
                schema: "incidents",
                table: "incidents",
                column: "triage_retry_at",
                filter: "triage_retry_at IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_incidents_triage_retry_at",
                schema: "incidents",
                table: "incidents");

            migrationBuilder.DropColumn(
                name: "triage_attempts",
                schema: "incidents",
                table: "incidents");

            migrationBuilder.DropColumn(
                name: "triage_retry_at",
                schema: "incidents",
                table: "incidents");
        }
    }
}
