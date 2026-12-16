using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AstrologyMatches.Profiles.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddResidenceCity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "residence_city",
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
                name: "residence_city",
                schema: "profiles",
                table: "profiles");
        }
    }
}
