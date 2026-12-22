using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LateInterest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "late_interest_lines",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    complex_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_fee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_date = table.Column<DateOnly>(type: "date", nullable: false),
                    to_date = table.Column<DateOnly>(type: "date", nullable: false),
                    days = table.Column<int>(type: "integer", nullable: false),
                    base_amount = table.Column<decimal>(type: "numeric(14,0)", precision: 14, scale: 0, nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    value = table.Column<decimal>(type: "numeric(14,3)", precision: 14, scale: 3, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,0)", precision: 14, scale: 0, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_late_interest_lines", x => x.id);
                    table.ForeignKey(
                        name: "fk_late_interest_lines_fees_fee_id",
                        column: x => x.fee_id,
                        principalSchema: "finance",
                        principalTable: "fees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_late_interest_lines_fees_source_fee_id",
                        column: x => x.source_fee_id,
                        principalSchema: "finance",
                        principalTable: "fees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "late_interest_settings",
                schema: "finance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    complex_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    value = table.Column<decimal>(type: "numeric(14,3)", precision: 14, scale: 3, nullable: false),
                    max_monthly_percent = table.Column<decimal>(type: "numeric(7,3)", precision: 7, scale: 3, nullable: false),
                    reminder_days = table.Column<int>(type: "integer", nullable: false),
                    starts_on = table.Column<DateOnly>(type: "date", nullable: false),
                    by_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_late_interest_settings", x => x.id);
                    table.ForeignKey(
                        name: "fk_late_interest_settings_complexes_complex_id",
                        column: x => x.complex_id,
                        principalSchema: "residential",
                        principalTable: "complexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "payment_reminders",
                schema: "finance",
                columns: table => new
                {
                    fee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_reminders", x => new { x.fee_id, x.kind });
                    table.ForeignKey(
                        name: "fk_payment_reminders_fees_fee_id",
                        column: x => x.fee_id,
                        principalSchema: "finance",
                        principalTable: "fees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_late_interest_lines_complex_id_unit_id",
                schema: "finance",
                table: "late_interest_lines",
                columns: new[] { "complex_id", "unit_id" });

            migrationBuilder.CreateIndex(
                name: "ix_late_interest_lines_fee_id",
                schema: "finance",
                table: "late_interest_lines",
                column: "fee_id");

            migrationBuilder.CreateIndex(
                name: "ix_late_interest_lines_source_fee_id_from_date",
                schema: "finance",
                table: "late_interest_lines",
                columns: new[] { "source_fee_id", "from_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_late_interest_settings_complex_id_starts_on",
                schema: "finance",
                table: "late_interest_settings",
                columns: new[] { "complex_id", "starts_on" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "late_interest_lines",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "late_interest_settings",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "payment_reminders",
                schema: "finance");
        }
    }
}
