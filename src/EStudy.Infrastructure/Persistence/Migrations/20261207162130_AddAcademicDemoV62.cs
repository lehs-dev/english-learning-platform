using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAcademicDemoV62 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.EnsureSchema(
                name: "academic");

            migrationBuilder.AddColumn<Guid>(
                name: "AcademicSessionId",
                schema: "engagement",
                table: "XpLedger",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Assignments",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Instructions = table.Column<string>(type: "nvarchar(1200)", maxLength: 1200, nullable: false),
                    ActivityId = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Assignments_AspNetUsers_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Learners",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Learners", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Learners_AspNetUsers_Id",
                        column: x => x.Id,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Sessions",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sessions_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Site",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Announcement = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Site", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_AcademicSessionId",
                schema: "engagement",
                table: "XpLedger",
                column: "AcademicSessionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger",
                sql: "(\n    (([Kind] = 'LessonCompleted' AND [Delta] = 20 OR [Kind] = 'LessonPerfect' AND [Delta] = 10\n        OR [Kind] = 'SectionCompleted' AND [Delta] = 50)\n        AND [SessionId] IS NOT NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NULL)\n    OR ([Kind] = 'DueReview' AND [Delta] = 2 AND [SessionId] IS NULL AND [ReviewLogId] IS NOT NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NULL)\n    OR (([Kind] = 'SelfStudyCompleted' AND [Delta] = 20 OR [Kind] = 'SelfStudyReview' AND [Delta] = 2)\n        AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NOT NULL)\n    OR ([Kind] = 'DailyGoal' AND [Delta] = 15 AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NOT NULL AND [AcademicSessionId] IS NULL)\n)\nAND [OriginalGrantId] IS NULL AND [OriginalGrantDelta] IS NULL AND [ModeratedBy] IS NULL\nAND [ModerationRequestId] IS NULL AND [ModerationReason] IS NULL AND [RecordedAt] IS NULL\nOR ([Kind] = 'Reversal' AND [OriginalGrantId] IS NOT NULL AND [OriginalGrantId] <> [Id]\n    AND [OriginalGrantDelta] IS NOT NULL AND [OriginalGrantDelta] > 0 AND [Delta] = -[OriginalGrantDelta]\n    AND [ModeratedBy] IS NOT NULL AND [ModerationRequestId] IS NOT NULL\n    AND [ModerationReason] IS NOT NULL AND LEN(LTRIM(RTRIM([ModerationReason]))) BETWEEN 1 AND 1000\n    AND [RecordedAt] IS NOT NULL AND [RecordedAt] >= [OccurredAt] AND DATEPART(TZOFFSET,[RecordedAt]) = 0\n    AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_AuthorId_DueAt",
                schema: "academic",
                table: "Assignments",
                columns: new[] { "AuthorId", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_CourseVersionId",
                schema: "academic",
                table: "Assignments",
                column: "CourseVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_LearnerId_DueAt",
                schema: "academic",
                table: "Assignments",
                columns: new[] { "LearnerId", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_LearnerId_UpdatedAt",
                schema: "academic",
                table: "Sessions",
                columns: new[] { "LearnerId", "UpdatedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_XpLedger_Sessions_AcademicSessionId",
                schema: "engagement",
                table: "XpLedger",
                column: "AcademicSessionId",
                principalSchema: "academic",
                principalTable: "Sessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_XpLedger_Sessions_AcademicSessionId",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropTable(
                name: "Assignments",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "Learners",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "Sessions",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "Site",
                schema: "academic");

            migrationBuilder.DropIndex(
                name: "IX_XpLedger_AcademicSessionId",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropColumn(
                name: "AcademicSessionId",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.AddCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger",
                sql: "(\n    (([Kind] = 'LessonCompleted' AND [Delta] = 20 OR [Kind] = 'LessonPerfect' AND [Delta] = 10\n        OR [Kind] = 'SectionCompleted' AND [Delta] = 50)\n        AND [SessionId] IS NOT NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL)\n    OR ([Kind] = 'DueReview' AND [Delta] = 2 AND [SessionId] IS NULL AND [ReviewLogId] IS NOT NULL AND [StudyDayId] IS NULL)\n    OR ([Kind] = 'DailyGoal' AND [Delta] = 15 AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NOT NULL)\n)\nAND [OriginalGrantId] IS NULL AND [OriginalGrantDelta] IS NULL AND [ModeratedBy] IS NULL\nAND [ModerationRequestId] IS NULL AND [ModerationReason] IS NULL AND [RecordedAt] IS NULL\nOR ([Kind] = 'Reversal' AND [OriginalGrantId] IS NOT NULL AND [OriginalGrantId] <> [Id]\n    AND [OriginalGrantDelta] IS NOT NULL AND [OriginalGrantDelta] > 0 AND [Delta] = -[OriginalGrantDelta]\n    AND [ModeratedBy] IS NOT NULL AND [ModerationRequestId] IS NOT NULL\n    AND [ModerationReason] IS NOT NULL AND LEN(LTRIM(RTRIM([ModerationReason]))) BETWEEN 1 AND 1000\n    AND [RecordedAt] IS NOT NULL AND [RecordedAt] >= [OccurredAt] AND DATEPART(TZOFFSET,[RecordedAt]) = 0\n    AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL)");
        }
    }
}
