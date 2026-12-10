using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_LearningRelationships_Id_EnrollmentId_CourseVersionId",
                schema: "learning",
                table: "LearningRelationships",
                columns: new[] { "Id", "EnrollmentId", "CourseVersionId" });

            migrationBuilder.CreateTable(
                name: "TeacherAssignments",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelationshipId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelationshipRevisionAtAssignment = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousAssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Instructions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RequirePass = table.Column<bool>(type: "bit", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Feedback = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FeedbackAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherAssignments", x => x.Id);
                    table.UniqueConstraint("AK_TeacherAssignments_Id_RelationshipId_LessonId", x => new { x.Id, x.RelationshipId, x.LessonId });
                    table.CheckConstraint("CK_TeacherAssignments_Cancel", "([CancelledAt] IS NULL AND [CancelReason] IS NULL) OR ([CancelledAt] IS NOT NULL AND [CancelledAt]>=[AssignedAt])");
                    table.CheckConstraint("CK_TeacherAssignments_Feedback", "([Feedback] IS NULL AND [FeedbackAt] IS NULL) OR ([Feedback] IS NOT NULL AND LEN([Feedback]) BETWEEN 1 AND 1000 AND [FeedbackAt] IS NOT NULL AND [FeedbackAt]>=[AssignedAt] AND [CancelledAt] IS NULL)");
                    table.CheckConstraint("CK_TeacherAssignments_Instruction", "LEN([Instructions]) BETWEEN 1 AND 2000");
                    table.CheckConstraint("CK_TeacherAssignments_Previous", "[PreviousAssignmentId] IS NULL OR [PreviousAssignmentId]<>[Id]");
                    table.ForeignKey(
                        name: "FK_TeacherAssignments_LearningRelationships_RelationshipId_EnrollmentId_CourseVersionId",
                        columns: x => new { x.RelationshipId, x.EnrollmentId, x.CourseVersionId },
                        principalSchema: "learning",
                        principalTable: "LearningRelationships",
                        principalColumns: new[] { "Id", "EnrollmentId", "CourseVersionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherAssignments_Lessons_CourseVersionId_LessonId",
                        columns: x => new { x.CourseVersionId, x.LessonId },
                        principalSchema: "content",
                        principalTable: "Lessons",
                        principalColumns: new[] { "CourseVersionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherAssignments_TeacherAssignments_PreviousAssignmentId_RelationshipId_LessonId",
                        columns: x => new { x.PreviousAssignmentId, x.RelationshipId, x.LessonId },
                        principalSchema: "learning",
                        principalTable: "TeacherAssignments",
                        principalColumns: new[] { "Id", "RelationshipId", "LessonId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_CourseVersionId_LessonId",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "CourseVersionId", "LessonId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_EnrollmentId_DueAt_Id",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "EnrollmentId", "DueAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_PreviousAssignmentId",
                schema: "learning",
                table: "TeacherAssignments",
                column: "PreviousAssignmentId",
                unique: true,
                filter: "[PreviousAssignmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_PreviousAssignmentId_RelationshipId_LessonId",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "PreviousAssignmentId", "RelationshipId", "LessonId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_RelationshipId_AssignedAt_Id",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "RelationshipId", "AssignedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_RelationshipId_EnrollmentId_CourseVersionId",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "RelationshipId", "EnrollmentId", "CourseVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_RelationshipId_LessonId",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "RelationshipId", "LessonId" },
                unique: true,
                filter: "[PreviousAssignmentId] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [learning].[TeacherAssignments]) THROW 51000, 'Assignment history prevents downgrade.', 1;");

            migrationBuilder.DropTable(
                name: "TeacherAssignments",
                schema: "learning");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_LearningRelationships_Id_EnrollmentId_CourseVersionId",
                schema: "learning",
                table: "LearningRelationships");
        }
    }
}
