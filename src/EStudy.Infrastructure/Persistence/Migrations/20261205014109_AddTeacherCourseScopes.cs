using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherCourseScopes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TransferFromRelationshipId",
                schema: "learning",
                table: "LearningRelationships",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TransferFromRevision",
                schema: "learning",
                table: "LearningRelationships",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_LearningRelationships_Id_EnrollmentId",
                schema: "learning",
                table: "LearningRelationships",
                columns: new[] { "Id", "EnrollmentId" });

            migrationBuilder.CreateTable(
                name: "TeacherCourseScopes",
                schema: "content",
                columns: table => new
                {
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnchorVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChangedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Authoring = table.Column<bool>(type: "bit", nullable: false),
                    Guidance = table.Column<bool>(type: "bit", nullable: false),
                    Analytics = table.Column<bool>(type: "bit", nullable: false),
                    ChangedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherCourseScopes", x => new { x.TeacherId, x.CourseId });
                    table.ForeignKey(
                        name: "FK_TeacherCourseScopes_AspNetUsers_ChangedBy",
                        column: x => x.ChangedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherCourseScopes_CourseVersions_CourseId_AnchorVersionId",
                        columns: x => new { x.CourseId, x.AnchorVersionId },
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumns: new[] { "CourseId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherCourseScopes_TeacherAccountLinks_TeacherId",
                        column: x => x.TeacherId,
                        principalSchema: "identity",
                        principalTable: "TeacherAccountLinks",
                        principalColumn: "TeacherId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_TransferFromRelationshipId",
                schema: "learning",
                table: "LearningRelationships",
                column: "TransferFromRelationshipId",
                unique: true,
                filter: "[TransferFromRelationshipId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_TransferFromRelationshipId_EnrollmentId",
                schema: "learning",
                table: "LearningRelationships",
                columns: new[] { "TransferFromRelationshipId", "EnrollmentId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_LearningRelationships_Transfer",
                schema: "learning",
                table: "LearningRelationships",
                sql: "([TransferFromRelationshipId] IS NULL AND [TransferFromRevision] IS NULL) OR ([TransferFromRelationshipId] IS NOT NULL AND [TransferFromRevision] IS NOT NULL AND [TransferFromRelationshipId]<>[Id])");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherCourseScopes_ChangedBy",
                schema: "content",
                table: "TeacherCourseScopes",
                column: "ChangedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherCourseScopes_CourseId_AnchorVersionId",
                schema: "content",
                table: "TeacherCourseScopes",
                columns: new[] { "CourseId", "AnchorVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherCourseScopes_CourseId_TeacherId",
                schema: "content",
                table: "TeacherCourseScopes",
                columns: new[] { "CourseId", "TeacherId" });

            migrationBuilder.AddForeignKey(
                name: "FK_LearningRelationships_LearningRelationships_TransferFromRelationshipId_EnrollmentId",
                schema: "learning",
                table: "LearningRelationships",
                columns: new[] { "TransferFromRelationshipId", "EnrollmentId" },
                principalSchema: "learning",
                principalTable: "LearningRelationships",
                principalColumns: new[] { "Id", "EnrollmentId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [content].[TeacherCourseScopes]) OR EXISTS (SELECT 1 FROM [learning].[LearningRelationships] WHERE [TransferFromRelationshipId] IS NOT NULL) THROW 51000, 'Course assignment or transfer provenance prevents downgrade.', 1;");

            migrationBuilder.DropForeignKey(
                name: "FK_LearningRelationships_LearningRelationships_TransferFromRelationshipId_EnrollmentId",
                schema: "learning",
                table: "LearningRelationships");

            migrationBuilder.DropTable(
                name: "TeacherCourseScopes",
                schema: "content");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_LearningRelationships_Id_EnrollmentId",
                schema: "learning",
                table: "LearningRelationships");

            migrationBuilder.DropIndex(
                name: "IX_LearningRelationships_TransferFromRelationshipId",
                schema: "learning",
                table: "LearningRelationships");

            migrationBuilder.DropIndex(
                name: "IX_LearningRelationships_TransferFromRelationshipId_EnrollmentId",
                schema: "learning",
                table: "LearningRelationships");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LearningRelationships_Transfer",
                schema: "learning",
                table: "LearningRelationships");

            migrationBuilder.DropColumn(
                name: "TransferFromRelationshipId",
                schema: "learning",
                table: "LearningRelationships");

            migrationBuilder.DropColumn(
                name: "TransferFromRevision",
                schema: "learning",
                table: "LearningRelationships");
        }
    }
}
