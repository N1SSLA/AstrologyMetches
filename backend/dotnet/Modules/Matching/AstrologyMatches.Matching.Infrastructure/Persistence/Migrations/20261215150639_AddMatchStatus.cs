using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AstrologyMatches.Matching.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "status",
                schema: "matching",
                table: "matches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                // Исправлено вручную: EF сгенерировал "", но все мэтчи, созданные до этой миграции, активны,
                // а пустая строка не превращается в MatchStatus при чтении
                defaultValue: "Active");

            migrationBuilder.AddColumn<Guid>(
                name: "unmatched_by",
                schema: "matching",
                table: "matches",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "status",
                schema: "matching",
                table: "matches");

            migrationBuilder.DropColumn(
                name: "unmatched_by",
                schema: "matching",
                table: "matches");
        }
    }
}
