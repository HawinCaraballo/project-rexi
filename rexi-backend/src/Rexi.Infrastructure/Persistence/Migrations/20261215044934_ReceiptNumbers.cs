using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReceiptNumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "receipt_number",
                schema: "finance",
                table: "payments",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_payments_complex_id_receipt_number",
                schema: "finance",
                table: "payments",
                columns: new[] { "complex_id", "receipt_number" },
                unique: true,
                filter: "receipt_number IS NOT NULL");

            // Solo se anula lo aplicado: los pagos aplicados o anulados antes de esta migración reciben su consecutivo.
            migrationBuilder.Sql("""
                UPDATE finance.payments p SET receipt_number = n.rn
                FROM (SELECT id, ROW_NUMBER() OVER (PARTITION BY complex_id ORDER BY created_at, id) AS rn
                      FROM finance.payments
                      WHERE status IN ('Applied', 'Voided')) n
                WHERE p.id = n.id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_payments_complex_id_receipt_number",
                schema: "finance",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "receipt_number",
                schema: "finance",
                table: "payments");
        }
    }
}
