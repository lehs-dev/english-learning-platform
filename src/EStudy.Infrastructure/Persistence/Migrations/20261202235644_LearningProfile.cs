using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LearningProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LearningProfiles",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Level = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Goal = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Accent = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    DailyMinutes = table.Column<int>(type: "int", nullable: false),
                    TimeZoneId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    LeaderboardDisplayMode = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    LeaderboardDisplayName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Rev = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningProfiles", x => x.UserId);
                    table.CheckConstraint("CK_LearningProfiles_Accent", "[Accent] IS NULL OR [Accent] IN ('US','UK')");
                    table.CheckConstraint("CK_LearningProfiles_DisplayMode", "[LeaderboardDisplayMode] IN ('ShowName','Anonymous')");
                    table.CheckConstraint("CK_LearningProfiles_Level", "[Level] IN ('A1','A2','B1','B2','C1','C2')");
                    table.CheckConstraint("CK_LearningProfiles_Minutes", "[DailyMinutes] BETWEEN 5 AND 180");
                    table.ForeignKey(
                        name: "FK_LearningProfiles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LearningProfiles",
                schema: "identity");
        }
    }
}
