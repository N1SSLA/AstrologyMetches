using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AstrologyMatches.Profiles.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "bio",
                schema: "profiles",
                table: "profiles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "gender",
                schema: "profiles",
                table: "profiles",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "interests",
                schema: "profiles",
                table: "profiles",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "looking_for",
                schema: "profiles",
                table: "profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "bio",
                schema: "profiles",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "gender",
                schema: "profiles",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "interests",
                schema: "profiles",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "looking_for",
                schema: "profiles",
                table: "profiles");
        }
    }
}
