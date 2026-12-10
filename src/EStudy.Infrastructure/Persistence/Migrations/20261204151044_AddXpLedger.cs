using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddXpLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "engagement");

            migrationBuilder.CreateTable(
                name: "XpLedger",
                schema: "engagement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Kind = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Delta = table.Column<int>(type: "int", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReviewLogId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_XpLedger", x => x.Id);
                    table.CheckConstraint("CK_XpLedger_Source", "(([Kind] = 'LessonCompleted' AND [Delta] = 20 OR [Kind] = 'LessonPerfect' AND [Delta] = 10)\n    AND [SessionId] IS NOT NULL AND [ReviewLogId] IS NULL)\nOR ([Kind] = 'DueReview' AND [Delta] = 2 AND [SessionId] IS NULL AND [ReviewLogId] IS NOT NULL)");
                    table.CheckConstraint("CK_XpLedger_Utc", "DATEPART(TZOFFSET, [OccurredAt]) = 0");
                    table.ForeignKey(
                        name: "FK_XpLedger_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_XpLedger_ReviewLogs_ReviewLogId",
                        column: x => x.ReviewLogId,
                        principalSchema: "retention",
                        principalTable: "ReviewLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_XpLedger_SessionCompletions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "SessionCompletions",
                        principalColumn: "SessionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_LearnerId_SourceKey",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "LearnerId", "SourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_OccurredAt_Id",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "OccurredAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_ReviewLogId",
                schema: "engagement",
                table: "XpLedger",
                column: "ReviewLogId");

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_SessionId",
                schema: "engagement",
                table: "XpLedger",
                column: "SessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC(N'
                    IF EXISTS (SELECT 1 FROM engagement.XpLedger)
                        THROW 51072, ''Downgrade would remove committed XP entries.'', 1;
                ');
                """);
            migrationBuilder.DropTable(
                name: "XpLedger",
                schema: "engagement");
        }
    }
}
