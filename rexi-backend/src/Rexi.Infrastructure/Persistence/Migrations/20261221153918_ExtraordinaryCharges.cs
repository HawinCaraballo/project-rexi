using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExtraordinaryCharges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "extraordinary_charges",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    complex_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    act_reference = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    charge_date = table.Column<DateOnly>(type: "date", nullable: false),
                    split = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,0)", precision: 14, scale: 0, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancel_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_extraordinary_charges", x => x.id);
                    table.ForeignKey(
                        name: "fk_extraordinary_charges_complexes_complex_id",
                        column: x => x.complex_id,
                        principalSchema: "residential",
                        principalTable: "complexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "extraordinary_charge_shares",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    charge_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,0)", precision: 14, scale: 0, nullable: false),
                    fee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_extraordinary_charge_shares", x => x.id);
                    table.ForeignKey(
                        name: "fk_extraordinary_charge_shares_extraordinary_charges_charge_id",
                        column: x => x.charge_id,
                        principalSchema: "finance",
                        principalTable: "extraordinary_charges",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_extraordinary_charge_shares_fees_fee_id",
                        column: x => x.fee_id,
                        principalSchema: "finance",
                        principalTable: "fees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_extraordinary_charge_shares_units_unit_id",
                        column: x => x.unit_id,
                        principalSchema: "residential",
                        principalTable: "units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_extraordinary_charge_shares_charge_id_unit_id",
                schema: "finance",
                table: "extraordinary_charge_shares",
                columns: new[] { "charge_id", "unit_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_extraordinary_charge_shares_fee_id",
                schema: "finance",
                table: "extraordinary_charge_shares",
                column: "fee_id");

            migrationBuilder.CreateIndex(
                name: "ix_extraordinary_charge_shares_unit_id_fee_id",
                schema: "finance",
                table: "extraordinary_charge_shares",
                columns: new[] { "unit_id", "fee_id" });

            migrationBuilder.CreateIndex(
                name: "ix_extraordinary_charges_complex_id_charge_date",
                schema: "finance",
                table: "extraordinary_charges",
                columns: new[] { "complex_id", "charge_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "extraordinary_charge_shares",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "extraordinary_charges",
                schema: "finance");
        }
    }
}
