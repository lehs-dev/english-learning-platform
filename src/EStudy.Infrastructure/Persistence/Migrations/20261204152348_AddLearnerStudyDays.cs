using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLearnerStudyDays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.AddColumn<Guid>(
                name: "StudyDayId",
                schema: "engagement",
                table: "XpLedger",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StudyDays",
                schema: "engagement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    TimeZoneId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    GoalMinutes = table.Column<int>(type: "int", nullable: false),
                    StartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ActiveTicks = table.Column<long>(type: "bigint", nullable: false),
                    GoalReachedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    QualifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    QualifyingSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    QualifyingReviewLogId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyDays", x => x.Id);
                    table.UniqueConstraint("AK_StudyDays_LearnerId_Id", x => new { x.LearnerId, x.Id });
                    table.CheckConstraint("CK_StudyDays_Goal", "[GoalMinutes] BETWEEN 5 AND 180 AND [ActiveTicks] >= 0 AND\n(([GoalReachedAt] IS NULL AND [ActiveTicks] < CAST([GoalMinutes] AS bigint) * 600000000) OR\n([GoalReachedAt] IS NOT NULL AND DATEPART(TZOFFSET, [GoalReachedAt]) = 0\n    AND [ActiveTicks] >= CAST([GoalMinutes] AS bigint) * 600000000))");
                    table.CheckConstraint("CK_StudyDays_Qualification", "([QualifiedAt] IS NULL AND [QualifyingSessionId] IS NULL AND [QualifyingReviewLogId] IS NULL)\nOR ([QualifiedAt] IS NOT NULL AND [QualifiedAt] >= [StartUtc] AND [QualifiedAt] < [EndUtc]\n    AND DATEPART(TZOFFSET, [QualifiedAt]) = 0 AND\n    (([QualifyingSessionId] IS NULL AND [QualifyingReviewLogId] IS NOT NULL) OR\n    ([QualifyingSessionId] IS NOT NULL AND [QualifyingReviewLogId] IS NULL)))");
                    table.CheckConstraint("CK_StudyDays_Window", "[StartUtc] < [EndUtc] AND DATEPART(TZOFFSET, [StartUtc]) = 0 AND DATEPART(TZOFFSET, [EndUtc]) = 0");
                    table.ForeignKey(
                        name: "FK_StudyDays_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudyDays_ReviewLogs_QualifyingReviewLogId",
                        column: x => x.QualifyingReviewLogId,
                        principalSchema: "retention",
                        principalTable: "ReviewLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudyDays_SessionCompletions_QualifyingSessionId",
                        column: x => x.QualifyingSessionId,
                        principalSchema: "learning",
                        principalTable: "SessionCompletions",
                        principalColumn: "SessionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudyDayIntervals",
                schema: "engagement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyDayId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyDayIntervals", x => x.Id);
                    table.CheckConstraint("CK_StudyDayIntervals_Range", "[StartUtc] < [EndUtc] AND DATEPART(TZOFFSET, [StartUtc]) = 0 AND DATEPART(TZOFFSET, [EndUtc]) = 0");
                    table.ForeignKey(
                        name: "FK_StudyDayIntervals_StudyDays_StudyDayId",
                        column: x => x.StudyDayId,
                        principalSchema: "engagement",
                        principalTable: "StudyDays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_LearnerId_StudyDayId",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "LearnerId", "StudyDayId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger",
                sql: "(([Kind] = 'LessonCompleted' AND [Delta] = 20 OR [Kind] = 'LessonPerfect' AND [Delta] = 10)\n    AND [SessionId] IS NOT NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL)\nOR ([Kind] = 'DueReview' AND [Delta] = 2 AND [SessionId] IS NULL AND [ReviewLogId] IS NOT NULL AND [StudyDayId] IS NULL)\nOR ([Kind] = 'DailyGoal' AND [Delta] = 15 AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_StudyDayIntervals_StudyDayId",
                schema: "engagement",
                table: "StudyDayIntervals",
                column: "StudyDayId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyDays_LearnerId_Date",
                schema: "engagement",
                table: "StudyDays",
                columns: new[] { "LearnerId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyDays_LearnerId_EndUtc",
                schema: "engagement",
                table: "StudyDays",
                columns: new[] { "LearnerId", "EndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyDays_QualifyingReviewLogId",
                schema: "engagement",
                table: "StudyDays",
                column: "QualifyingReviewLogId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyDays_QualifyingSessionId",
                schema: "engagement",
                table: "StudyDays",
                column: "QualifyingSessionId");

            migrationBuilder.AddForeignKey(
                name: "FK_XpLedger_StudyDays_LearnerId_StudyDayId",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "LearnerId", "StudyDayId" },
                principalSchema: "engagement",
                principalTable: "StudyDays",
                principalColumns: new[] { "LearnerId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM engagement.StudyDays)
                    THROW 51072, 'Learner study-day data must be preserved.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_XpLedger_StudyDays_LearnerId_StudyDayId",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropTable(
                name: "StudyDayIntervals",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "StudyDays",
                schema: "engagement");

            migrationBuilder.DropIndex(
                name: "IX_XpLedger_LearnerId_StudyDayId",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropColumn(
                name: "StudyDayId",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.AddCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger",
                sql: "(([Kind] = 'LessonCompleted' AND [Delta] = 20 OR [Kind] = 'LessonPerfect' AND [Delta] = 10)\n    AND [SessionId] IS NOT NULL AND [ReviewLogId] IS NULL)\nOR ([Kind] = 'DueReview' AND [Delta] = 2 AND [SessionId] IS NULL AND [ReviewLogId] IS NOT NULL)");
        }
    }
}
