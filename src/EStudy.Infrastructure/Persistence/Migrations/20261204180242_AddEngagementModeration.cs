using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEngagementModeration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.AddColumn<Guid>(
                name: "ModeratedBy",
                schema: "engagement",
                table: "XpLedger",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ModerationReason",
                schema: "engagement",
                table: "XpLedger",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ModerationRequestId",
                schema: "engagement",
                table: "XpLedger",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OriginalGrantDelta",
                schema: "engagement",
                table: "XpLedger",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OriginalGrantId",
                schema: "engagement",
                table: "XpLedger",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RecordedAt",
                schema: "engagement",
                table: "XpLedger",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_XpLedger_Id_LearnerId_Delta_OccurredAt",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "Id", "LearnerId", "Delta", "OccurredAt" });

            migrationBuilder.CreateTable(
                name: "LeaderboardModerationEvents",
                schema: "engagement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Excluded = table.Column<bool>(type: "bit", nullable: false),
                    PreviousEventId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaderboardModerationEvents", x => x.Id);
                    table.UniqueConstraint("AK_LeaderboardModerationEvents_LearnerId_Id", x => new { x.LearnerId, x.Id });
                    table.CheckConstraint("CK_LeaderboardModeration_Predecessor", "([PreviousEventId] IS NULL AND [Excluded]=1) OR ([PreviousEventId] IS NOT NULL AND [PreviousEventId]<>[Id])");
                    table.CheckConstraint("CK_LeaderboardModeration_Reason", "LEN(LTRIM(RTRIM([Reason]))) BETWEEN 1 AND 1000");
                    table.CheckConstraint("CK_LeaderboardModeration_Utc", "DATEPART(TZOFFSET,[OccurredAt])=0");
                    table.ForeignKey(
                        name: "FK_LeaderboardModerationEvents_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LeaderboardModerationEvents_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LeaderboardModerationEvents_LeaderboardModerationEvents_LearnerId_PreviousEventId",
                        columns: x => new { x.LearnerId, x.PreviousEventId },
                        principalSchema: "engagement",
                        principalTable: "LeaderboardModerationEvents",
                        principalColumns: new[] { "LearnerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_ModeratedBy_ModerationRequestId",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "ModeratedBy", "ModerationRequestId" },
                unique: true,
                filter: "[ModeratedBy] IS NOT NULL AND [ModerationRequestId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_OriginalGrantId",
                schema: "engagement",
                table: "XpLedger",
                column: "OriginalGrantId",
                unique: true,
                filter: "[OriginalGrantId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_OriginalGrantId_LearnerId_OriginalGrantDelta_OccurredAt",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "OriginalGrantId", "LearnerId", "OriginalGrantDelta", "OccurredAt" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger",
                sql: "(\n    (([Kind] = 'LessonCompleted' AND [Delta] = 20 OR [Kind] = 'LessonPerfect' AND [Delta] = 10\n        OR [Kind] = 'SectionCompleted' AND [Delta] = 50)\n        AND [SessionId] IS NOT NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL)\n    OR ([Kind] = 'DueReview' AND [Delta] = 2 AND [SessionId] IS NULL AND [ReviewLogId] IS NOT NULL AND [StudyDayId] IS NULL)\n    OR ([Kind] = 'DailyGoal' AND [Delta] = 15 AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NOT NULL)\n)\nAND [OriginalGrantId] IS NULL AND [OriginalGrantDelta] IS NULL AND [ModeratedBy] IS NULL\nAND [ModerationRequestId] IS NULL AND [ModerationReason] IS NULL AND [RecordedAt] IS NULL\nOR ([Kind] = 'Reversal' AND [OriginalGrantId] IS NOT NULL AND [OriginalGrantId] <> [Id]\n    AND [OriginalGrantDelta] IS NOT NULL AND [OriginalGrantDelta] > 0 AND [Delta] = -[OriginalGrantDelta]\n    AND [ModeratedBy] IS NOT NULL AND [ModerationRequestId] IS NOT NULL\n    AND [ModerationReason] IS NOT NULL AND LEN(LTRIM(RTRIM([ModerationReason]))) BETWEEN 1 AND 1000\n    AND [RecordedAt] IS NOT NULL AND [RecordedAt] >= [OccurredAt] AND DATEPART(TZOFFSET,[RecordedAt]) = 0\n    AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_LeaderboardModerationEvents_ActorId_RequestId",
                schema: "engagement",
                table: "LeaderboardModerationEvents",
                columns: new[] { "ActorId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeaderboardModerationEvents_LearnerId_PreviousEventId",
                schema: "engagement",
                table: "LeaderboardModerationEvents",
                columns: new[] { "LearnerId", "PreviousEventId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_XpLedger_AspNetUsers_ModeratedBy",
                schema: "engagement",
                table: "XpLedger",
                column: "ModeratedBy",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_XpLedger_XpLedger_OriginalGrantId_LearnerId_OriginalGrantDelta_OccurredAt",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "OriginalGrantId", "LearnerId", "OriginalGrantDelta", "OccurredAt" },
                principalSchema: "engagement",
                principalTable: "XpLedger",
                principalColumns: new[] { "Id", "LearnerId", "Delta", "OccurredAt" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [engagement].[XpLedger] WHERE [Kind] IN ('Reversal','SectionCompleted')) OR EXISTS (SELECT 1 FROM [engagement].[LeaderboardModerationEvents]) THROW 51085, 'Engagement facts exist; use roll-forward remediation.', 1;");
            migrationBuilder.DropForeignKey(
                name: "FK_XpLedger_AspNetUsers_ModeratedBy",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropForeignKey(
                name: "FK_XpLedger_XpLedger_OriginalGrantId_LearnerId_OriginalGrantDelta_OccurredAt",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropTable(
                name: "LeaderboardModerationEvents",
                schema: "engagement");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_XpLedger_Id_LearnerId_Delta_OccurredAt",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropIndex(
                name: "IX_XpLedger_ModeratedBy_ModerationRequestId",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropIndex(
                name: "IX_XpLedger_OriginalGrantId",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropIndex(
                name: "IX_XpLedger_OriginalGrantId_LearnerId_OriginalGrantDelta_OccurredAt",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropColumn(
                name: "ModeratedBy",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropColumn(
                name: "ModerationReason",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropColumn(
                name: "ModerationRequestId",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropColumn(
                name: "OriginalGrantDelta",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropColumn(
                name: "OriginalGrantId",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.DropColumn(
                name: "RecordedAt",
                schema: "engagement",
                table: "XpLedger");

            migrationBuilder.AddCheckConstraint(
                name: "CK_XpLedger_Source",
                schema: "engagement",
                table: "XpLedger",
                sql: "(([Kind] = 'LessonCompleted' AND [Delta] = 20 OR [Kind] = 'LessonPerfect' AND [Delta] = 10)\n    AND [SessionId] IS NOT NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL)\nOR ([Kind] = 'DueReview' AND [Delta] = 2 AND [SessionId] IS NULL AND [ReviewLogId] IS NOT NULL AND [StudyDayId] IS NULL)\nOR ([Kind] = 'DailyGoal' AND [Delta] = 15 AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NOT NULL)");
        }
    }
}
