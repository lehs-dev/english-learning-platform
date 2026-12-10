using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVersionedCurricula : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_VocabularyGroups_CollectionId_Id",
                schema: "retention",
                table: "VocabularyGroups",
                columns: new[] { "CollectionId", "Id" });

            migrationBuilder.CreateTable(
                name: "CurriculumVersions",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PathId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Level = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumVersions", x => x.Id);
                    table.CheckConstraint("CK_CurriculumVersions_Number", "[Number] > 0");
                });

            migrationBuilder.CreateTable(
                name: "CurriculumChapters",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurriculumVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LogicalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumChapters", x => x.Id);
                    table.UniqueConstraint("AK_CurriculumChapters_CurriculumVersionId_Id", x => new { x.CurriculumVersionId, x.Id });
                    table.CheckConstraint("CK_CurriculumChapters_Position", "[Position] > 0");
                    table.ForeignKey(
                        name: "FK_CurriculumChapters_CurriculumVersions_CurriculumVersionId",
                        column: x => x.CurriculumVersionId,
                        principalSchema: "learning",
                        principalTable: "CurriculumVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LearnerPathSelections",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurriculumVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SelectedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearnerPathSelections", x => x.Id);
                    table.CheckConstraint("CK_LearnerPathSelections_Time", "[EndedAt] IS NULL OR [EndedAt] >= [SelectedAt]");
                    table.ForeignKey(
                        name: "FK_LearnerPathSelections_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LearnerPathSelections_CurriculumVersions_CurriculumVersionId",
                        column: x => x.CurriculumVersionId,
                        principalSchema: "learning",
                        principalTable: "CurriculumVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CurriculumItems",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurriculumVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChapterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LogicalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VocabularyCollectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VocabularyGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumItems", x => x.Id);
                    table.CheckConstraint("CK_CurriculumItems_Position", "[Position] > 0");
                    table.CheckConstraint("CK_CurriculumItems_Resource", "([Kind] IN ('SentenceLesson', 'GrammarLesson') AND [CourseVersionId] IS NOT NULL AND [LessonId] IS NOT NULL\n AND [VocabularyCollectionId] IS NULL AND [VocabularyGroupId] IS NULL)\nOR ([Kind] = 'VocabularyGroup' AND [CourseVersionId] IS NULL AND [LessonId] IS NULL\n AND [VocabularyCollectionId] IS NOT NULL AND [VocabularyGroupId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_CurriculumItems_CurriculumChapters_CurriculumVersionId_ChapterId",
                        columns: x => new { x.CurriculumVersionId, x.ChapterId },
                        principalSchema: "learning",
                        principalTable: "CurriculumChapters",
                        principalColumns: new[] { "CurriculumVersionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CurriculumItems_Lessons_CourseVersionId_LessonId",
                        columns: x => new { x.CourseVersionId, x.LessonId },
                        principalSchema: "content",
                        principalTable: "Lessons",
                        principalColumns: new[] { "CourseVersionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CurriculumItems_VocabularyGroups_VocabularyCollectionId_VocabularyGroupId",
                        columns: x => new { x.VocabularyCollectionId, x.VocabularyGroupId },
                        principalSchema: "retention",
                        principalTable: "VocabularyGroups",
                        principalColumns: new[] { "CollectionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumChapters_CurriculumVersionId_LogicalId",
                schema: "learning",
                table: "CurriculumChapters",
                columns: new[] { "CurriculumVersionId", "LogicalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumChapters_CurriculumVersionId_Position",
                schema: "learning",
                table: "CurriculumChapters",
                columns: new[] { "CurriculumVersionId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumItems_ChapterId_Position",
                schema: "learning",
                table: "CurriculumItems",
                columns: new[] { "ChapterId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumItems_CourseVersionId_LessonId",
                schema: "learning",
                table: "CurriculumItems",
                columns: new[] { "CourseVersionId", "LessonId" });

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumItems_CurriculumVersionId_ChapterId",
                schema: "learning",
                table: "CurriculumItems",
                columns: new[] { "CurriculumVersionId", "ChapterId" });

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumItems_CurriculumVersionId_LogicalId",
                schema: "learning",
                table: "CurriculumItems",
                columns: new[] { "CurriculumVersionId", "LogicalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumItems_VocabularyCollectionId_VocabularyGroupId",
                schema: "learning",
                table: "CurriculumItems",
                columns: new[] { "VocabularyCollectionId", "VocabularyGroupId" });

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumVersions_PathId_Number",
                schema: "learning",
                table: "CurriculumVersions",
                columns: new[] { "PathId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LearnerPathSelections_CurriculumVersionId",
                schema: "learning",
                table: "LearnerPathSelections",
                column: "CurriculumVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_LearnerPathSelections_LearnerId",
                schema: "learning",
                table: "LearnerPathSelections",
                column: "LearnerId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LearnerPathSelections_LearnerId_SelectedAt_Id",
                schema: "learning",
                table: "LearnerPathSelections",
                columns: new[] { "LearnerId", "SelectedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC(N'
                    IF EXISTS (SELECT 1 FROM learning.CurriculumVersions)
                        THROW 51069, ''Downgrade would remove curriculum composition and selection history.'', 1;
                ');
                """);
            migrationBuilder.DropTable(
                name: "CurriculumItems",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "LearnerPathSelections",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "CurriculumChapters",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "CurriculumVersions",
                schema: "learning");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_VocabularyGroups_CollectionId_Id",
                schema: "retention",
                table: "VocabularyGroups");
        }
    }
}
