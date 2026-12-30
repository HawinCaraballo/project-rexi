using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GateOfflineEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "local_id",
                schema: "gate",
                table: "events",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "review_reason",
                schema: "gate",
                table: "events",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "reviewed_at",
                schema: "gate",
                table: "events",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "reviewed_by",
                schema: "gate",
                table: "events",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "synced_at",
                schema: "gate",
                table: "events",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "synced_by",
                schema: "gate",
                table: "events",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_events_complex_id_local_id",
                schema: "gate",
                table: "events",
                columns: new[] { "complex_id", "local_id" },
                unique: true,
                filter: "local_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_events_complex_id_local_id",
                schema: "gate",
                table: "events");

            migrationBuilder.DropColumn(
                name: "local_id",
                schema: "gate",
                table: "events");

            migrationBuilder.DropColumn(
                name: "review_reason",
                schema: "gate",
                table: "events");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                schema: "gate",
                table: "events");

            migrationBuilder.DropColumn(
                name: "reviewed_by",
                schema: "gate",
                table: "events");

            migrationBuilder.DropColumn(
                name: "synced_at",
                schema: "gate",
                table: "events");

            migrationBuilder.DropColumn(
                name: "synced_by",
                schema: "gate",
                table: "events");
        }
    }
}
