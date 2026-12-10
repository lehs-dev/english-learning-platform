using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionAssistance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AnswerSubmissions_Points",
                schema: "learning",
                table: "AnswerSubmissions");

            migrationBuilder.AddColumn<string>(
                name: "Hint",
                schema: "learning",
                table: "SessionActivities",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Hint",
                schema: "content",
                table: "Exercises",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HintUsed",
                schema: "learning",
                table: "AnswerSubmissions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Revealed",
                schema: "learning",
                table: "AnswerSubmissions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "SessionAssistance",
                schema: "learning",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExerciseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    BlockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ExpectedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResultRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionAssistance", x => new { x.SessionId, x.ExerciseId, x.Kind });
                    table.CheckConstraint("CK_SessionAssistance_Kind", "[Kind] IN ('Hint', 'Reveal')");
                    table.ForeignKey(
                        name: "FK_SessionAssistance_SessionActivities_SessionId_BlockId",
                        columns: x => new { x.SessionId, x.BlockId },
                        principalSchema: "learning",
                        principalTable: "SessionActivities",
                        principalColumns: new[] { "SessionId", "BlockId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessionAssistance_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_SessionActivities_Hint",
                schema: "learning",
                table: "SessionActivities",
                sql: "[Hint] IS NULL OR [Type] = 'Exercise'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnswerSubmissions_Points",
                schema: "learning",
                table: "AnswerSubmissions",
                sql: "[MaxPoints] BETWEEN 1 AND 100 AND (([IsCorrect] = 1 AND [Revealed] = 0 AND [EarnedPoints] = [MaxPoints]) OR (([IsCorrect] = 0 OR [Revealed] = 1) AND [EarnedPoints] = 0))");

            migrationBuilder.CreateIndex(
                name: "IX_SessionAssistance_SessionId_BlockId",
                schema: "learning",
                table: "SessionAssistance",
                columns: new[] { "SessionId", "BlockId" });

            migrationBuilder.CreateIndex(
                name: "UX_SessionAssistance_RequestKey",
                schema: "learning",
                table: "SessionAssistance",
                columns: new[] { "SessionId", "RequestKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC(N'
                    IF EXISTS (SELECT 1 FROM learning.SessionAssistance)
                        OR EXISTS (SELECT 1 FROM content.Exercises WHERE Hint IS NOT NULL)
                        OR EXISTS (SELECT 1 FROM learning.SessionActivities WHERE Hint IS NOT NULL)
                        OR EXISTS (SELECT 1 FROM learning.AnswerSubmissions WHERE HintUsed = 1 OR Revealed = 1)
                        THROW 51000, ''Downgrade would remove stored learning assistance.'', 1;
                ');
                """);

            migrationBuilder.DropTable(
                name: "SessionAssistance",
                schema: "learning");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SessionActivities_Hint",
                schema: "learning",
                table: "SessionActivities");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AnswerSubmissions_Points",
                schema: "learning",
                table: "AnswerSubmissions");

            migrationBuilder.DropColumn(
                name: "Hint",
                schema: "learning",
                table: "SessionActivities");

            migrationBuilder.DropColumn(
                name: "Hint",
                schema: "content",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "HintUsed",
                schema: "learning",
                table: "AnswerSubmissions");

            migrationBuilder.DropColumn(
                name: "Revealed",
                schema: "learning",
                table: "AnswerSubmissions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnswerSubmissions_Points",
                schema: "learning",
                table: "AnswerSubmissions",
                sql: "[MaxPoints] BETWEEN 1 AND 100 AND [EarnedPoints] BETWEEN 0 AND [MaxPoints] AND (([IsCorrect] = 1 AND [EarnedPoints] = [MaxPoints]) OR ([IsCorrect] = 0 AND [EarnedPoints] = 0))");
        }
    }
}
