using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseSections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Lessons_CourseVersionId_Position",
                schema: "content",
                table: "Lessons");

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                schema: "content",
                table: "Lessons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Sections",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Objective = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Position = table.Column<int>(type: "int", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sections", x => x.Id);
                    table.CheckConstraint("CK_Sections_Position", "[Position] >= 1");
                    table.ForeignKey(
                        name: "FK_Sections_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Backfill: one default section ("Bài học") per version that
            // already has lessons, then move every pre-UC-19 lesson into its
            // version's default section, keeping its Id, title, instruction
            // and position. Versions without lessons get no section yet.
            migrationBuilder.Sql("""
                INSERT INTO content.Sections (Id, Title, Objective, Position, IsDefault, CourseVersionId)
                SELECT NEWID(), N'Bài học', NULL, 1, 1, v.Id
                FROM content.CourseVersions AS v
                WHERE EXISTS (SELECT 1 FROM content.Lessons AS l WHERE l.CourseVersionId = v.Id)
                  AND NOT EXISTS (SELECT 1 FROM content.Sections AS s WHERE s.CourseVersionId = v.Id);
                UPDATE l SET l.SectionId = s.Id
                FROM content.Lessons AS l
                INNER JOIN content.Sections AS s ON s.CourseVersionId = l.CourseVersionId AND s.IsDefault = 1;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "SectionId",
                schema: "content",
                table: "Lessons",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_CourseVersionId",
                schema: "content",
                table: "Lessons",
                column: "CourseVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_SectionId_Position",
                schema: "content",
                table: "Lessons",
                columns: new[] { "SectionId", "Position" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Lessons_Position",
                schema: "content",
                table: "Lessons",
                sql: "[Position] >= 1");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_CourseVersionId_Position",
                schema: "content",
                table: "Sections",
                columns: new[] { "CourseVersionId", "Position" },
                unique: true);

            // One cascade path to Lessons only: change the direct
            // CourseVersions → Lessons FK to NO ACTION before adding the
            // Sections → Lessons cascade FK, or SQL Server rejects the
            // migration with error 1785 (multiple cascade paths).
            migrationBuilder.DropForeignKey(
                name: "FK_Lessons_CourseVersions_CourseVersionId",
                schema: "content",
                table: "Lessons");

            migrationBuilder.AddForeignKey(
                name: "FK_Lessons_CourseVersions_CourseVersionId",
                schema: "content",
                table: "Lessons",
                column: "CourseVersionId",
                principalSchema: "content",
                principalTable: "CourseVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.AddForeignKey(
                name: "FK_Lessons_Sections_SectionId",
                schema: "content",
                table: "Lessons",
                column: "SectionId",
                principalSchema: "content",
                principalTable: "Sections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Lessons_Sections_SectionId",
                schema: "content",
                table: "Lessons");

            migrationBuilder.DropTable(
                name: "Sections",
                schema: "content");

            // Restore the direct CourseVersions → Lessons cascade FK.
            migrationBuilder.DropForeignKey(
                name: "FK_Lessons_CourseVersions_CourseVersionId",
                schema: "content",
                table: "Lessons");

            migrationBuilder.AddForeignKey(
                name: "FK_Lessons_CourseVersions_CourseVersionId",
                schema: "content",
                table: "Lessons",
                column: "CourseVersionId",
                principalSchema: "content",
                principalTable: "CourseVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.DropIndex(
                name: "IX_Lessons_CourseVersionId",
                schema: "content",
                table: "Lessons");

            migrationBuilder.DropIndex(
                name: "IX_Lessons_SectionId_Position",
                schema: "content",
                table: "Lessons");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Lessons_Position",
                schema: "content",
                table: "Lessons");

            migrationBuilder.DropColumn(
                name: "SectionId",
                schema: "content",
                table: "Lessons");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_CourseVersionId_Position",
                schema: "content",
                table: "Lessons",
                columns: new[] { "CourseVersionId", "Position" },
                unique: true);
        }
    }
}
