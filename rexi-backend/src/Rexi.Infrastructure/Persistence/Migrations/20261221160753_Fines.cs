using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Fines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "fines");

            migrationBuilder.AddColumn<decimal>(
                name: "fine_amount",
                schema: "finance",
                table: "fees",
                type: "numeric(14,0)",
                precision: 14,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "fines",
                schema: "fines",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    complex_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    offense = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    evidence_key = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    proposed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    proposed_by_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,0)", precision: 14, scale: 0, nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    decision_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    appeal_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    appeal_file_key = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    appealed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    appeal_resolution = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    final_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    fee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fines", x => x.id);
                    table.ForeignKey(
                        name: "fk_fines_complexes_complex_id",
                        column: x => x.complex_id,
                        principalSchema: "residential",
                        principalTable: "complexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_fines_fees_fee_id",
                        column: x => x.fee_id,
                        principalSchema: "finance",
                        principalTable: "fees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_fines_units_unit_id",
                        column: x => x.unit_id,
                        principalSchema: "residential",
                        principalTable: "units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fine_events",
                schema: "fines",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    fine_id = table.Column<Guid>(type: "uuid", nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    by = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fine_events", x => x.id);
                    table.ForeignKey(
                        name: "fk_fine_events_fines_fine_id",
                        column: x => x.fine_id,
                        principalSchema: "fines",
                        principalTable: "fines",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_fine_events_fine_id_at",
                schema: "fines",
                table: "fine_events",
                columns: new[] { "fine_id", "at" });

            migrationBuilder.CreateIndex(
                name: "ix_fines_complex_id_status_created_at_id",
                schema: "fines",
                table: "fines",
                columns: new[] { "complex_id", "status", "created_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_fines_fee_id",
                schema: "fines",
                table: "fines",
                column: "fee_id");

            migrationBuilder.CreateIndex(
                name: "ix_fines_unit_id_status",
                schema: "fines",
                table: "fines",
                columns: new[] { "unit_id", "status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "fine_events",
                schema: "fines");

            migrationBuilder.DropTable(
                name: "fines",
                schema: "fines");

            migrationBuilder.DropColumn(
                name: "fine_amount",
                schema: "finance",
                table: "fees");
        }
    }
}
