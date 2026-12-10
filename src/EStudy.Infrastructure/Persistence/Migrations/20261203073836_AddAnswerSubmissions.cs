using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAnswerSubmissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AnswerSubmissions",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExerciseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    ResponseJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EvaluatorVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    EarnedPoints = table.Column<int>(type: "int", nullable: false),
                    MaxPoints = table.Column<int>(type: "int", nullable: false),
                    Feedback = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ResultRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnswerSubmissions", x => x.Id);
                    table.CheckConstraint("CK_AnswerSubmissions_Attempt", "[AttemptNumber] >= 1");
                    table.CheckConstraint("CK_AnswerSubmissions_Points", "[MaxPoints] BETWEEN 1 AND 100 AND [EarnedPoints] BETWEEN 0 AND [MaxPoints] AND (([IsCorrect] = 1 AND [EarnedPoints] = [MaxPoints]) OR ([IsCorrect] = 0 AND [EarnedPoints] = 0))");
                    table.ForeignKey(
                        name: "FK_AnswerSubmissions_SessionActivities_SessionId_BlockId",
                        columns: x => new { x.SessionId, x.BlockId },
                        principalSchema: "learning",
                        principalTable: "SessionActivities",
                        principalColumns: new[] { "SessionId", "BlockId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AnswerSubmissions_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnswerSubmissions_SessionId_BlockId",
                schema: "learning",
                table: "AnswerSubmissions",
                columns: new[] { "SessionId", "BlockId" });

            migrationBuilder.CreateIndex(
                name: "UX_AnswerSubmissions_Session_Exercise_Attempt",
                schema: "learning",
                table: "AnswerSubmissions",
                columns: new[] { "SessionId", "ExerciseId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_AnswerSubmissions_Session_Key",
                schema: "learning",
                table: "AnswerSubmissions",
                columns: new[] { "SessionId", "RequestKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnswerSubmissions",
                schema: "learning");
        }
    }
}
