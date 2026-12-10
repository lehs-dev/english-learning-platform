using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PreviousRevision",
                schema: "retention",
                table: "ReviewLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DailyPlans",
                schema: "engagement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyDayId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    TimeZoneId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    GoalMinutes = table.Column<int>(type: "int", nullable: false),
                    StartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PlannerVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DurationVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StateJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyPlans", x => x.Id);
                    table.UniqueConstraint("AK_DailyPlans_Id_LearnerId", x => new { x.Id, x.LearnerId });
                    table.CheckConstraint("CK_DailyPlans_Goal", "[GoalMinutes] BETWEEN 5 AND 180");
                    table.CheckConstraint("CK_DailyPlans_State", "ISJSON([StateJson]) = 1");
                    table.CheckConstraint("CK_DailyPlans_Window", "[StartUtc] < [EndUtc] AND DATEPART(TZOFFSET,[StartUtc])=0 AND DATEPART(TZOFFSET,[EndUtc])=0");
                    table.ForeignKey(
                        name: "FK_DailyPlans_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DailyPlans_StudyDays_StudyDayId",
                        column: x => x.StudyDayId,
                        principalSchema: "engagement",
                        principalTable: "StudyDays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DailyPlanReceipts",
                schema: "engagement",
                columns: table => new
                {
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    ExpectedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyPlanReceipts", x => new { x.LearnerId, x.RequestId });
                    table.ForeignKey(
                        name: "FK_DailyPlanReceipts_DailyPlans_PlanId_LearnerId",
                        columns: x => new { x.PlanId, x.LearnerId },
                        principalSchema: "engagement",
                        principalTable: "DailyPlans",
                        principalColumns: new[] { "Id", "LearnerId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReviewLogs_LearnerVocabularyId_PreviousRevision",
                schema: "retention",
                table: "ReviewLogs",
                columns: new[] { "LearnerVocabularyId", "PreviousRevision" },
                unique: true,
                filter: "[PreviousRevision] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DailyPlanReceipts_PlanId_LearnerId",
                schema: "engagement",
                table: "DailyPlanReceipts",
                columns: new[] { "PlanId", "LearnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_DailyPlans_LearnerId_Date",
                schema: "engagement",
                table: "DailyPlans",
                columns: new[] { "LearnerId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyPlans_StudyDayId",
                schema: "engagement",
                table: "DailyPlans",
                column: "StudyDayId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [engagement].[DailyPlans]) OR EXISTS (SELECT 1 FROM [retention].[ReviewLogs] WHERE [PreviousRevision] IS NOT NULL) THROW 51084, 'Daily Plan or review provenance facts exist; use roll-forward remediation.', 1;");
            migrationBuilder.DropTable(
                name: "DailyPlanReceipts",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "DailyPlans",
                schema: "engagement");

            migrationBuilder.DropIndex(
                name: "IX_ReviewLogs_LearnerVocabularyId_PreviousRevision",
                schema: "retention",
                table: "ReviewLogs");

            migrationBuilder.DropColumn(
                name: "PreviousRevision",
                schema: "retention",
                table: "ReviewLogs");
        }
    }
}
