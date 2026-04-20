using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aion2Info.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Characters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    ServerId = table.Column<int>(type: "INTEGER", nullable: false),
                    ServerName = table.Column<string>(type: "TEXT", nullable: false),
                    JobCode = table.Column<int>(type: "INTEGER", nullable: false),
                    JobName = table.Column<string>(type: "TEXT", nullable: false),
                    CombatPower = table.Column<int>(type: "INTEGER", nullable: false),
                    CombatScore = table.Column<int>(type: "INTEGER", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Characters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CombatSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ClientId = table.Column<string>(type: "TEXT", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ElapsedSeconds = table.Column<double>(type: "REAL", nullable: false),
                    TotalPartyDamage = table.Column<long>(type: "INTEGER", nullable: false),
                    Target = table.Column<string>(type: "TEXT", nullable: false),
                    TargetMaxHp = table.Column<long>(type: "INTEGER", nullable: false),
                    DungeonId = table.Column<int>(type: "INTEGER", nullable: true),
                    DungeonName = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CombatSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BossDebuffRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CombatSessionId = table.Column<int>(type: "INTEGER", nullable: false),
                    BuffId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    IconUrl = table.Column<string>(type: "TEXT", nullable: false),
                    UptimeSeconds = table.Column<double>(type: "REAL", nullable: false),
                    UptimePercent = table.Column<double>(type: "REAL", nullable: false),
                    CasterName = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BossDebuffRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BossDebuffRecords_CombatSessions_CombatSessionId",
                        column: x => x.CombatSessionId,
                        principalTable: "CombatSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlayerRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CombatSessionId = table.Column<int>(type: "INTEGER", nullable: false),
                    CharacterId = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalDamage = table.Column<long>(type: "INTEGER", nullable: false),
                    Dps = table.Column<long>(type: "INTEGER", nullable: false),
                    WallDps = table.Column<long>(type: "INTEGER", nullable: false),
                    DamagePercent = table.Column<double>(type: "REAL", nullable: false),
                    CritRate = table.Column<double>(type: "REAL", nullable: false),
                    HealTotal = table.Column<long>(type: "INTEGER", nullable: false),
                    IsUploader = table.Column<bool>(type: "INTEGER", nullable: false),
                    CombatPower = table.Column<int>(type: "INTEGER", nullable: false),
                    CombatScore = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlayerRecords_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PlayerRecords_CombatSessions_CombatSessionId",
                        column: x => x.CombatSessionId,
                        principalTable: "CombatSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TimelineEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CombatSessionId = table.Column<int>(type: "INTEGER", nullable: false),
                    Second = table.Column<int>(type: "INTEGER", nullable: false),
                    PlayersJson = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimelineEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TimelineEntries_CombatSessions_CombatSessionId",
                        column: x => x.CombatSessionId,
                        principalTable: "CombatSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BuffRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PlayerRecordId = table.Column<int>(type: "INTEGER", nullable: false),
                    BuffId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    IconUrl = table.Column<string>(type: "TEXT", nullable: false),
                    UptimeSeconds = table.Column<double>(type: "REAL", nullable: false),
                    UptimePercent = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BuffRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BuffRecords_PlayerRecords_PlayerRecordId",
                        column: x => x.PlayerRecordId,
                        principalTable: "PlayerRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SkillRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PlayerRecordId = table.Column<int>(type: "INTEGER", nullable: false),
                    SkillName = table.Column<string>(type: "TEXT", nullable: false),
                    SkillIconUrl = table.Column<string>(type: "TEXT", nullable: false),
                    SkillType = table.Column<string>(type: "TEXT", nullable: true),
                    Specs = table.Column<string>(type: "TEXT", nullable: true),
                    TotalDamage = table.Column<long>(type: "INTEGER", nullable: false),
                    Percent = table.Column<double>(type: "REAL", nullable: false),
                    Dps = table.Column<long>(type: "INTEGER", nullable: false),
                    HitCount = table.Column<int>(type: "INTEGER", nullable: false),
                    CritCount = table.Column<int>(type: "INTEGER", nullable: false),
                    BackCount = table.Column<int>(type: "INTEGER", nullable: false),
                    HardHitCount = table.Column<int>(type: "INTEGER", nullable: false),
                    PerfectCount = table.Column<int>(type: "INTEGER", nullable: false),
                    MultiHitCount = table.Column<int>(type: "INTEGER", nullable: false),
                    BlockCount = table.Column<int>(type: "INTEGER", nullable: false),
                    EvadeCount = table.Column<int>(type: "INTEGER", nullable: false),
                    MinDamage = table.Column<long>(type: "INTEGER", nullable: false),
                    MaxDamage = table.Column<long>(type: "INTEGER", nullable: false),
                    AvgDamage = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SkillRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SkillRecords_PlayerRecords_PlayerRecordId",
                        column: x => x.PlayerRecordId,
                        principalTable: "PlayerRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BossDebuffRecords_CombatSessionId",
                table: "BossDebuffRecords",
                column: "CombatSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_BuffRecords_PlayerRecordId",
                table: "BuffRecords",
                column: "PlayerRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_Character_Name_ServerId",
                table: "Characters",
                columns: new[] { "Name", "ServerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CombatSession_DungeonId",
                table: "CombatSessions",
                column: "DungeonId");

            migrationBuilder.CreateIndex(
                name: "IX_CombatSession_Target",
                table: "CombatSessions",
                column: "Target");

            migrationBuilder.CreateIndex(
                name: "IX_CombatSession_Timestamp",
                table: "CombatSessions",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerRecord_CharacterId",
                table: "PlayerRecords",
                column: "CharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerRecord_CombatSessionId",
                table: "PlayerRecords",
                column: "CombatSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerRecord_Dps",
                table: "PlayerRecords",
                column: "Dps");

            migrationBuilder.CreateIndex(
                name: "IX_SkillRecords_PlayerRecordId",
                table: "SkillRecords",
                column: "PlayerRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_TimelineEntries_CombatSessionId",
                table: "TimelineEntries",
                column: "CombatSessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BossDebuffRecords");

            migrationBuilder.DropTable(
                name: "BuffRecords");

            migrationBuilder.DropTable(
                name: "SkillRecords");

            migrationBuilder.DropTable(
                name: "TimelineEntries");

            migrationBuilder.DropTable(
                name: "PlayerRecords");

            migrationBuilder.DropTable(
                name: "Characters");

            migrationBuilder.DropTable(
                name: "CombatSessions");
        }
    }
}
