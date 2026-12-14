using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AstrologyMatches.Profiles.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileBirthData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "name",
                schema: "profiles",
                table: "profiles",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "birth_data",
                schema: "profiles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date_of_birth = table.Column<DateOnly>(type: "date", nullable: false),
                    time_of_birth = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    time_zone = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    hide_birth_time = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_birth_data", x => x.id);
                    table.ForeignKey(
                        name: "fk_birth_data_profiles_profile_id",
                        column: x => x.profile_id,
                        principalSchema: "profiles",
                        principalTable: "profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_birth_data_profile_id",
                schema: "profiles",
                table: "birth_data",
                column: "profile_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "birth_data",
                schema: "profiles");

            migrationBuilder.DropColumn(
                name: "name",
                schema: "profiles",
                table: "profiles");
        }
    }
}
