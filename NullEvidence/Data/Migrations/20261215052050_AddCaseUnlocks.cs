using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NullEvidence.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCaseUnlocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlayerCaseUnlocks",
                columns: table => new
                {
                    PlayerId = table.Column<int>(type: "INTEGER", nullable: false),
                    CaseId = table.Column<string>(type: "TEXT", nullable: false),
                    UnlockedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UnlockSource = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerCaseUnlocks", x => new { x.PlayerId, x.CaseId });
                    table.ForeignKey(
                        name: "FK_PlayerCaseUnlocks_Players_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Players",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                INSERT INTO PlayerCaseUnlocks (PlayerId, CaseId, UnlockedUtc, UnlockSource)
                SELECT Id, '001', CURRENT_TIMESTAMP, 'Legacy' FROM Players;

                INSERT INTO PlayerCaseUnlocks (PlayerId, CaseId, UnlockedUtc, UnlockSource)
                SELECT DISTINCT PlayerId, '002', CURRENT_TIMESTAMP, 'Legacy' FROM Investigations
                WHERE CaseId = '002' OR (CaseId = '001' AND Status = 'Completed');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlayerCaseUnlocks");
        }
    }
}
