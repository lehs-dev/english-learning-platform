using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseSummaryObjectiveTopics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Objective",
                schema: "content",
                table: "CourseVersions",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Summary",
                schema: "content",
                table: "CourseVersions",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Topics",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Topics", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VersionTopics",
                schema: "content",
                columns: table => new
                {
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TopicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VersionTopics", x => new { x.CourseVersionId, x.TopicId });
                    table.ForeignKey(
                        name: "FK_VersionTopics_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VersionTopics_Topics_TopicId",
                        column: x => x.TopicId,
                        principalSchema: "content",
                        principalTable: "Topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "content",
                table: "Topics",
                columns: new[] { "Id", "Name", "Slug" },
                values: new object[,]
                {
                    { new Guid("24b888f2-9264-4885-87f5-d62b65d8d211"), "Reading", "reading" },
                    { new Guid("318281e2-b1f3-464d-ba12-be2528166eeb"), "Speaking", "speaking" },
                    { new Guid("48bbe108-0f19-400d-81e6-db22a313c637"), "Travel", "travel" },
                    { new Guid("54c48f70-02ba-49c2-b91d-5c09c2fbcecb"), "Listening", "listening" },
                    { new Guid("574b9de6-8705-45dc-960b-5a1dc37002e2"), "Grammar", "grammar" },
                    { new Guid("aec8acef-eafd-4dc4-a43a-b2f9057db846"), "Pronunciation", "pronunciation" },
                    { new Guid("d175a7d4-748d-4498-bdbe-32062fbd1cd1"), "Vocabulary", "vocabulary" },
                    { new Guid("fa8a39c3-8913-49f2-bf79-40e33befb347"), "Writing", "writing" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Topics_Slug",
                schema: "content",
                table: "Topics",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VersionTopics_TopicId",
                schema: "content",
                table: "VersionTopics",
                column: "TopicId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VersionTopics",
                schema: "content");

            migrationBuilder.DropTable(
                name: "Topics",
                schema: "content");

            migrationBuilder.DropColumn(
                name: "Objective",
                schema: "content",
                table: "CourseVersions");

            migrationBuilder.DropColumn(
                name: "Summary",
                schema: "content",
                table: "CourseVersions");
        }
    }
}
