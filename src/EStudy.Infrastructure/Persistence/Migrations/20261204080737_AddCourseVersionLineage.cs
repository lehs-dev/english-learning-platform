using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseVersionLineage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LogicalId",
                schema: "content",
                table: "Sections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LogicalId",
                schema: "content",
                table: "Lessons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BasedOnVersionId",
                schema: "content",
                table: "CourseVersions",
                type: "uniqueidentifier",
                nullable: true);

            // The old Studio only created version 1. A higher imported
            // number does not establish whether any of its content was copied.
            migrationBuilder.Sql("""
                EXEC(N'
                    SELECT version.Id INTO #KnownOriginalVersions
                    FROM content.CourseVersions version
                    JOIN dbo.AspNetUsers author ON author.Id = version.AuthorId
                    WHERE version.Number = 1
                        AND version.CourseId <> ''00000000-0000-0000-0000-000000000000''
                        AND NOT EXISTS (SELECT 1 FROM content.CourseVersions sibling
                            WHERE sibling.CourseId = version.CourseId AND sibling.AuthorId <> version.AuthorId);

                    UPDATE section SET LogicalId = section.Id
                    FROM content.Sections section
                    JOIN #KnownOriginalVersions version ON version.Id = section.CourseVersionId;

                    UPDATE lesson SET LogicalId = lesson.Id
                    FROM content.Lessons lesson
                    JOIN #KnownOriginalVersions version ON version.Id = lesson.CourseVersionId
                    JOIN content.Sections section ON section.Id = lesson.SectionId
                        AND section.CourseVersionId = lesson.CourseVersionId;

                    DROP TABLE #KnownOriginalVersions;
                ');
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Sections_CourseVersionId_LogicalId",
                schema: "content",
                table: "Sections",
                columns: new[] { "CourseVersionId", "LogicalId" },
                unique: true,
                filter: "[LogicalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_CourseVersionId_LogicalId",
                schema: "content",
                table: "Lessons",
                columns: new[] { "CourseVersionId", "LogicalId" },
                unique: true,
                filter: "[LogicalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CourseVersions_CourseId_BasedOnVersionId",
                schema: "content",
                table: "CourseVersions",
                columns: new[] { "CourseId", "BasedOnVersionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_CourseVersions_CourseVersions_CourseId_BasedOnVersionId",
                schema: "content",
                table: "CourseVersions",
                columns: new[] { "CourseId", "BasedOnVersionId" },
                principalSchema: "content",
                principalTable: "CourseVersions",
                principalColumns: new[] { "CourseId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC(N'
                    IF EXISTS (SELECT 1 FROM content.CourseVersions WHERE BasedOnVersionId IS NOT NULL)
                        THROW 51064, ''Downgrade would lose course clone lineage.'', 1;
                ');
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_CourseVersions_CourseVersions_CourseId_BasedOnVersionId",
                schema: "content",
                table: "CourseVersions");

            migrationBuilder.DropIndex(
                name: "IX_Sections_CourseVersionId_LogicalId",
                schema: "content",
                table: "Sections");

            migrationBuilder.DropIndex(
                name: "IX_Lessons_CourseVersionId_LogicalId",
                schema: "content",
                table: "Lessons");

            migrationBuilder.DropIndex(
                name: "IX_CourseVersions_CourseId_BasedOnVersionId",
                schema: "content",
                table: "CourseVersions");

            migrationBuilder.DropColumn(
                name: "LogicalId",
                schema: "content",
                table: "Sections");

            migrationBuilder.DropColumn(
                name: "LogicalId",
                schema: "content",
                table: "Lessons");

            migrationBuilder.DropColumn(
                name: "BasedOnVersionId",
                schema: "content",
                table: "CourseVersions");
        }
    }
}
