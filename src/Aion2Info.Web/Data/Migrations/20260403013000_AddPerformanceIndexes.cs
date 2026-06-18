using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aion2Info.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_PlayerRecord_CharacterId_Dps",
                table: "PlayerRecords",
                columns: new[] { "CharacterId", "Dps" });

            migrationBuilder.CreateIndex(
                name: "IX_CombatSession_DungeonId_Timestamp",
                table: "CombatSessions",
                columns: new[] { "DungeonId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_Character_Name",
                table: "Characters",
                column: "Name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PlayerRecord_CharacterId_Dps",
                table: "PlayerRecords");

            migrationBuilder.DropIndex(
                name: "IX_CombatSession_DungeonId_Timestamp",
                table: "CombatSessions");

            migrationBuilder.DropIndex(
                name: "IX_Character_Name",
                table: "Characters");
        }
    }
}
