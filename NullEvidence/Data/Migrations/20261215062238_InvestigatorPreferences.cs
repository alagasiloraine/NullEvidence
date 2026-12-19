using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NullEvidence.Data.Migrations
{
    /// <inheritdoc />
    public partial class InvestigatorPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Accent",
                table: "PlayerSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "AmbientRain",
                table: "PlayerSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "DisableWrap",
                table: "PlayerSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HideLineNumbers",
                table: "PlayerSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SoundEffects",
                table: "PlayerSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Volume",
                table: "PlayerSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 35);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Accent",
                table: "PlayerSettings");

            migrationBuilder.DropColumn(
                name: "AmbientRain",
                table: "PlayerSettings");

            migrationBuilder.DropColumn(
                name: "DisableWrap",
                table: "PlayerSettings");

            migrationBuilder.DropColumn(
                name: "HideLineNumbers",
                table: "PlayerSettings");

            migrationBuilder.DropColumn(
                name: "SoundEffects",
                table: "PlayerSettings");

            migrationBuilder.DropColumn(
                name: "Volume",
                table: "PlayerSettings");
        }
    }
}
