using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GateShifts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "shifts",
                schema: "gate",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    complex_id = table.Column<Guid>(type: "uuid", nullable: false),
                    guard_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    device_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    opened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    closure = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shifts", x => x.id);
                    table.ForeignKey(
                        name: "fk_shifts_complexes_complex_id",
                        column: x => x.complex_id,
                        principalSchema: "residential",
                        principalTable: "complexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_shifts_complex_id_device_id",
                schema: "gate",
                table: "shifts",
                columns: new[] { "complex_id", "device_id" },
                unique: true,
                filter: "closed_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_shifts_complex_id_opened_at",
                schema: "gate",
                table: "shifts",
                columns: new[] { "complex_id", "opened_at" });

            migrationBuilder.CreateIndex(
                name: "ix_shifts_guard_user_id",
                schema: "gate",
                table: "shifts",
                column: "guard_user_id",
                unique: true,
                filter: "closed_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "shifts",
                schema: "gate");
        }
    }
}
