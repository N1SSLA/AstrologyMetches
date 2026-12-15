using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AstrologyMatches.Astrology.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompatibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compatibility_reports",
                schema: "astrology",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_a_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_b_id = table.Column<Guid>(type: "uuid", nullable: false),
                    calculated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_compatibility_reports", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "compatibility_aspects",
                schema: "astrology",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    compatibility_report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    is_harmonious = table.Column<bool>(type: "boolean", nullable: false),
                    is_passion_spark = table.Column<bool>(type: "boolean", nullable: false),
                    orb = table.Column<double>(type: "double precision", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_compatibility_aspects", x => x.id);
                    table.ForeignKey(
                        name: "fk_compatibility_aspects_compatibility_reports_compatibility_r",
                        column: x => x.compatibility_report_id,
                        principalSchema: "astrology",
                        principalTable: "compatibility_reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "compatibility_scores",
                schema: "astrology",
                columns: table => new
                {
                    compatibility_report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    match_percent = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_compatibility_scores", x => x.compatibility_report_id);
                    table.ForeignKey(
                        name: "fk_compatibility_scores_compatibility_reports_compatibility_re",
                        column: x => x.compatibility_report_id,
                        principalSchema: "astrology",
                        principalTable: "compatibility_reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_compatibility_aspects_compatibility_report_id_position",
                schema: "astrology",
                table: "compatibility_aspects",
                columns: new[] { "compatibility_report_id", "position" });

            migrationBuilder.CreateIndex(
                name: "ix_compatibility_reports_user_a_id_user_b_id",
                schema: "astrology",
                table: "compatibility_reports",
                columns: new[] { "user_a_id", "user_b_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compatibility_aspects",
                schema: "astrology");

            migrationBuilder.DropTable(
                name: "compatibility_scores",
                schema: "astrology");

            migrationBuilder.DropTable(
                name: "compatibility_reports",
                schema: "astrology");
        }
    }
}
