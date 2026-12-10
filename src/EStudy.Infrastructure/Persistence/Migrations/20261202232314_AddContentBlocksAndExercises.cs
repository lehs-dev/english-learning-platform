using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContentBlocksAndExercises : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContentBlocks",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SchemaVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentBlocks", x => x.Id);
                    table.CheckConstraint("CK_ContentBlocks_Position", "[Position] >= 1");
                    table.ForeignKey(
                        name: "FK_ContentBlocks_Lessons_LessonId",
                        column: x => x.LessonId,
                        principalSchema: "content",
                        principalTable: "Lessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Exercises",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EvaluatorVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    AnswerJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Feedback = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Required = table.Column<bool>(type: "bit", nullable: false),
                    MaxPoints = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exercises", x => x.Id);
                    table.CheckConstraint("CK_Exercises_MaxPoints", "[MaxPoints] BETWEEN 1 AND 100");
                    table.ForeignKey(
                        name: "FK_Exercises_ContentBlocks_BlockId",
                        column: x => x.BlockId,
                        principalSchema: "content",
                        principalTable: "ContentBlocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Backfill: every lesson's Instruction becomes its first
            // instruction block (position 1), keeping the text exactly.
            // Only then is the legacy single Instruction column dropped.
            migrationBuilder.Sql("""
                INSERT INTO content.ContentBlocks (Id, LessonId, Type, Position, Payload, SchemaVersion)
                SELECT NEWID(), l.Id, N'Instruction', 1, CAST(JSON_OBJECT('text': l.Instruction) AS nvarchar(max)), N'instruction/1'
                FROM content.Lessons AS l
                WHERE l.Instruction IS NOT NULL AND l.Instruction <> N'';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_ContentBlocks_LessonId_Position",
                schema: "content",
                table: "ContentBlocks",
                columns: new[] { "LessonId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_BlockId",
                schema: "content",
                table: "Exercises",
                column: "BlockId",
                unique: true);

            migrationBuilder.DropColumn(
                name: "Instruction",
                schema: "content",
                table: "Lessons");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Instruction",
                schema: "content",
                table: "Lessons",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            // Restore the legacy column from each lesson's first
            // instruction block before the block tables are dropped.
            migrationBuilder.Sql("""
                UPDATE l SET l.Instruction = JSON_VALUE(b.Payload, '$.text')
                FROM content.Lessons AS l
                INNER JOIN content.ContentBlocks AS b ON b.LessonId = l.Id AND b.Type = N'Instruction' AND b.Position = 1;
                """);

            migrationBuilder.DropTable(
                name: "Exercises",
                schema: "content");

            migrationBuilder.DropTable(
                name: "ContentBlocks",
                schema: "content");
        }
    }
}
