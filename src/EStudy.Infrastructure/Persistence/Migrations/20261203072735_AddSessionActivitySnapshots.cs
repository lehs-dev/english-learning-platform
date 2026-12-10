using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionActivitySnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AttemptSelection",
                schema: "learning",
                table: "Sessions",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdleTimeoutSeconds",
                schema: "learning",
                table: "Sessions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SnapshotVersion",
                schema: "learning",
                table: "Sessions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SessionActivities",
                schema: "learning",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExerciseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Position = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SchemaVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    EvaluatorVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    AnswerJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Feedback = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Required = table.Column<bool>(type: "bit", nullable: false),
                    MaxPoints = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionActivities", x => new { x.SessionId, x.BlockId });
                    table.CheckConstraint("CK_SessionActivities_Exercise", "([Type] = 'Instruction' AND [ExerciseId] IS NULL AND [EvaluatorVersion] IS NULL AND [AnswerJson] IS NULL AND [Feedback] IS NULL AND [Required] = 0 AND [MaxPoints] = 0) OR ([Type] = 'Exercise' AND [ExerciseId] IS NOT NULL AND [EvaluatorVersion] IS NOT NULL AND [AnswerJson] IS NOT NULL AND [MaxPoints] BETWEEN 1 AND 100)");
                    table.CheckConstraint("CK_SessionActivities_Position", "[Position] >= 1");
                    table.CheckConstraint("CK_SessionActivities_Type", "[Type] IN ('Instruction', 'Exercise')");
                    table.ForeignKey(
                        name: "FK_SessionActivities_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SessionActivities_SessionId_ExerciseId",
                schema: "learning",
                table: "SessionActivities",
                columns: new[] { "SessionId", "ExerciseId" },
                unique: true,
                filter: "[ExerciseId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SessionActivities_SessionId_Position",
                schema: "learning",
                table: "SessionActivities",
                columns: new[] { "SessionId", "Position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SessionActivities",
                schema: "learning");

            migrationBuilder.DropColumn(
                name: "AttemptSelection",
                schema: "learning",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "IdleTimeoutSeconds",
                schema: "learning",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "SnapshotVersion",
                schema: "learning",
                table: "Sessions");
        }
    }
}
