using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace Rexi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class KnowledgeAssistant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.AddColumn<int>(
                name: "index_attempts",
                schema: "knowledge",
                table: "document_versions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "index_status",
                schema: "knowledge",
                table: "document_versions",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Pending");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "indexed_at",
                schema: "knowledge",
                table: "document_versions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "indexed_with",
                schema: "knowledge",
                table: "document_versions",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "next_index_at",
                schema: "knowledge",
                table: "document_versions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "assistant_usage",
                schema: "knowledge",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    day = table.Column<DateOnly>(type: "date", nullable: false),
                    questions = table.Column<int>(type: "integer", nullable: false),
                    input_tokens = table.Column<int>(type: "integer", nullable: false),
                    output_tokens = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_assistant_usage", x => new { x.user_id, x.day });
                });

            migrationBuilder.CreateTable(
                name: "document_chunks",
                schema: "knowledge",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    complex_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    page = table.Column<int>(type: "integer", nullable: false),
                    section = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    text = table.Column<string>(type: "text", nullable: false),
                    embedding = table.Column<Vector>(type: "vector(768)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_chunks", x => x.id);
                    table.ForeignKey(
                        name: "fk_document_chunks_document_versions_version_id",
                        column: x => x.version_id,
                        principalSchema: "knowledge",
                        principalTable: "document_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_document_chunks_documents_document_id",
                        column: x => x.document_id,
                        principalSchema: "knowledge",
                        principalTable: "documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "unanswered_questions",
                schema: "knowledge",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    complex_id = table.Column<Guid>(type: "uuid", nullable: false),
                    text = table.Column<string>(type: "character varying(800)", maxLength: 800, nullable: false),
                    asked_on = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_unanswered_questions", x => x.id);
                    table.ForeignKey(
                        name: "fk_unanswered_questions_complexes_complex_id",
                        column: x => x.complex_id,
                        principalSchema: "residential",
                        principalTable: "complexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_document_chunks_complex_id",
                schema: "knowledge",
                table: "document_chunks",
                column: "complex_id");

            migrationBuilder.CreateIndex(
                name: "ix_document_chunks_document_id",
                schema: "knowledge",
                table: "document_chunks",
                column: "document_id");

            migrationBuilder.CreateIndex(
                name: "ix_document_chunks_embedding",
                schema: "knowledge",
                table: "document_chunks",
                column: "embedding")
                .Annotation("Npgsql:IndexMethod", "hnsw")
                .Annotation("Npgsql:IndexOperators", new[] { "vector_cosine_ops" });

            migrationBuilder.CreateIndex(
                name: "ix_document_chunks_version_id",
                schema: "knowledge",
                table: "document_chunks",
                column: "version_id");

            migrationBuilder.CreateIndex(
                name: "ix_unanswered_questions_complex_id_asked_on",
                schema: "knowledge",
                table: "unanswered_questions",
                columns: new[] { "complex_id", "asked_on" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assistant_usage",
                schema: "knowledge");

            migrationBuilder.DropTable(
                name: "document_chunks",
                schema: "knowledge");

            migrationBuilder.DropTable(
                name: "unanswered_questions",
                schema: "knowledge");

            migrationBuilder.DropColumn(
                name: "index_attempts",
                schema: "knowledge",
                table: "document_versions");

            migrationBuilder.DropColumn(
                name: "index_status",
                schema: "knowledge",
                table: "document_versions");

            migrationBuilder.DropColumn(
                name: "indexed_at",
                schema: "knowledge",
                table: "document_versions");

            migrationBuilder.DropColumn(
                name: "indexed_with",
                schema: "knowledge",
                table: "document_versions");

            migrationBuilder.DropColumn(
                name: "next_index_at",
                schema: "knowledge",
                table: "document_versions");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");
        }
    }
}
