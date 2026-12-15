using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Residential : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "residential");

            migrationBuilder.CreateTable(
                name: "complexes",
                schema: "residential",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    nit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    fee_method = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    annual_budget = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    fixed_monthly_fee = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    payment_deadline_day = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_complexes", x => x.id);
                    table.CheckConstraint("ck_complexes_payment_deadline_day", "payment_deadline_day BETWEEN 1 AND 28");
                });

            migrationBuilder.CreateTable(
                name: "complex_managers",
                schema: "residential",
                columns: table => new
                {
                    complex_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_complex_managers", x => new { x.complex_id, x.user_id });
                    table.ForeignKey(
                        name: "fk_complex_managers_complexes_complex_id",
                        column: x => x.complex_id,
                        principalSchema: "residential",
                        principalTable: "complexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "towers",
                schema: "residential",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    complex_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    floors = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_towers", x => x.id);
                    table.ForeignKey(
                        name: "fk_towers_complexes_complex_id",
                        column: x => x.complex_id,
                        principalSchema: "residential",
                        principalTable: "complexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "units",
                schema: "residential",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    complex_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tower_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    floor = table.Column<int>(type: "integer", nullable: true),
                    area_sqm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    coefficient = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    parking_coefficient = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: false),
                    storage_coefficient = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: false),
                    assigned_parking = table.Column<int>(type: "integer", nullable: false),
                    parking_slots = table.Column<List<string>>(type: "text[]", nullable: false),
                    storage = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_units", x => x.id);
                    table.ForeignKey(
                        name: "fk_units_complexes_complex_id",
                        column: x => x.complex_id,
                        principalSchema: "residential",
                        principalTable: "complexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_units_towers_tower_id",
                        column: x => x.tower_id,
                        principalSchema: "residential",
                        principalTable: "towers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_complex_managers_user_id",
                schema: "residential",
                table: "complex_managers",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_towers_complex_id_name",
                schema: "residential",
                table: "towers",
                columns: new[] { "complex_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_units_complex_id",
                schema: "residential",
                table: "units",
                column: "complex_id");

            migrationBuilder.CreateIndex(
                name: "ix_units_parking_slots",
                schema: "residential",
                table: "units",
                column: "parking_slots")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_units_tower_id_number",
                schema: "residential",
                table: "units",
                columns: new[] { "tower_id", "number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "complex_managers",
                schema: "residential");

            migrationBuilder.DropTable(
                name: "units",
                schema: "residential");

            migrationBuilder.DropTable(
                name: "towers",
                schema: "residential");

            migrationBuilder.DropTable(
                name: "complexes",
                schema: "residential");
        }
    }
}
