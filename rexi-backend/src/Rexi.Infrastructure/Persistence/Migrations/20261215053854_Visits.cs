using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Visits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "visitors");

            migrationBuilder.CreateTable(
                name: "visits",
                schema: "visitors",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    complex_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    resident_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    visitor_name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    visitor_document = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    plate = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    short_code = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    qr_token = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    starts_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ends_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    days = table.Column<List<int>>(type: "integer[]", nullable: false),
                    from = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    to = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    entered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    exited_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_visits", x => x.id);
                    table.ForeignKey(
                        name: "fk_visits_complexes_complex_id",
                        column: x => x.complex_id,
                        principalSchema: "residential",
                        principalTable: "complexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_visits_units_unit_id",
                        column: x => x.unit_id,
                        principalSchema: "residential",
                        principalTable: "units",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_visits_complex_id_entered_at",
                schema: "visitors",
                table: "visits",
                columns: new[] { "complex_id", "entered_at" });

            migrationBuilder.CreateIndex(
                name: "ix_visits_qr_token",
                schema: "visitors",
                table: "visits",
                column: "qr_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_visits_short_code",
                schema: "visitors",
                table: "visits",
                column: "short_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_visits_unit_id",
                schema: "visitors",
                table: "visits",
                column: "unit_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "visits",
                schema: "visitors");
        }
    }
}
