using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ZoneFees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "canon_amount",
                schema: "bookings",
                table: "zones",
                type: "numeric(14,0)",
                precision: 14,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "zone_fee_amount",
                schema: "finance",
                table: "fees",
                type: "numeric(14,0)",
                precision: 14,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "charged_at",
                schema: "bookings",
                table: "bookings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "fee_amount",
                schema: "bookings",
                table: "bookings",
                type: "numeric(14,0)",
                precision: 14,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "fee_id",
                schema: "bookings",
                table: "bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_bookings_fee_id",
                schema: "bookings",
                table: "bookings",
                column: "fee_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_bookings_fee_id",
                schema: "bookings",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "canon_amount",
                schema: "bookings",
                table: "zones");

            migrationBuilder.DropColumn(
                name: "zone_fee_amount",
                schema: "finance",
                table: "fees");

            migrationBuilder.DropColumn(
                name: "charged_at",
                schema: "bookings",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "fee_amount",
                schema: "bookings",
                table: "bookings");

            migrationBuilder.DropColumn(
                name: "fee_id",
                schema: "bookings",
                table: "bookings");
        }
    }
}
