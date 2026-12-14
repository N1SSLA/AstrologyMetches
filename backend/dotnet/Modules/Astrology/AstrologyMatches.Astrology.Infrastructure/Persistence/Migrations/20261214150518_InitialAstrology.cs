using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AstrologyMatches.Astrology.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialAstrology : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "astrology");

            migrationBuilder.CreateTable(
                name: "natal_charts",
                schema: "astrology",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    has_birth_time = table.Column<bool>(type: "boolean", nullable: false),
                    fire_percent = table.Column<int>(type: "integer", nullable: false),
                    earth_percent = table.Column<int>(type: "integer", nullable: false),
                    air_percent = table.Column<int>(type: "integer", nullable: false),
                    water_percent = table.Column<int>(type: "integer", nullable: false),
                    calculated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_natal_charts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "natal_positions",
                schema: "astrology",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    natal_chart_id = table.Column<Guid>(type: "uuid", nullable: false),
                    planet = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    sign = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    element = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_natal_positions", x => x.id);
                    table.ForeignKey(
                        name: "fk_natal_positions_natal_charts_natal_chart_id",
                        column: x => x.natal_chart_id,
                        principalSchema: "astrology",
                        principalTable: "natal_charts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_natal_charts_user_id",
                schema: "astrology",
                table: "natal_charts",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_natal_positions_natal_chart_id",
                schema: "astrology",
                table: "natal_positions",
                column: "natal_chart_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "natal_positions",
                schema: "astrology");

            migrationBuilder.DropTable(
                name: "natal_charts",
                schema: "astrology");
        }
    }
}
