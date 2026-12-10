using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Lessons_CourseVersionId",
                schema: "content",
                table: "Lessons");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Lessons_CourseVersionId_Id",
                schema: "content",
                table: "Lessons",
                columns: new[] { "CourseVersionId", "Id" });

            migrationBuilder.CreateTable(
                name: "Sessions",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Cursor = table.Column<int>(type: "int", nullable: false),
                    EffectivePassThreshold = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ThresholdSource = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    LessonTitle = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    LessonInstruction = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    StartRequestKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    StartPayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastActivityAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PausedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Id);
                    table.UniqueConstraint("AK_Sessions_Id_CourseVersionId_LessonId", x => new { x.Id, x.CourseVersionId, x.LessonId });
                    table.UniqueConstraint("AK_Sessions_Id_EnrollmentId_LessonId", x => new { x.Id, x.EnrollmentId, x.LessonId });
                    table.CheckConstraint("CK_Sessions_Cursor", "[Cursor] >= 0");
                    table.CheckConstraint("CK_Sessions_Status", "[Status] IN ('Active', 'Paused', 'Completed', 'Abandoned')");
                    table.CheckConstraint("CK_Sessions_Threshold", "[EffectivePassThreshold] >= 0 AND [EffectivePassThreshold] <= 100");
                    table.CheckConstraint("CK_Sessions_ThresholdSource", "[ThresholdSource] IN ('Global', 'Course', 'Lesson')");
                    table.ForeignKey(
                        name: "FK_Sessions_Enrollments_EnrollmentId_CourseVersionId",
                        columns: x => new { x.EnrollmentId, x.CourseVersionId },
                        principalSchema: "learning",
                        principalTable: "Enrollments",
                        principalColumns: new[] { "Id", "CourseVersionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sessions_Lessons_CourseVersionId_LessonId",
                        columns: x => new { x.CourseVersionId, x.LessonId },
                        principalSchema: "content",
                        principalTable: "Lessons",
                        principalColumns: new[] { "CourseVersionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SessionStartRequests",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionStartRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SessionStartRequests_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalSchema: "learning",
                        principalTable: "Enrollments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessionStartRequests_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_CourseVersionId_LessonId",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "CourseVersionId", "LessonId" });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_EnrollmentId_CourseVersionId",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "EnrollmentId", "CourseVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_EnrollmentId_LessonId",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "EnrollmentId", "LessonId" },
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_EnrollmentId_LessonId_Status_UpdatedAt_Id",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "EnrollmentId", "LessonId", "Status", "UpdatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_EnrollmentId_StartRequestKey",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "EnrollmentId", "StartRequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_Status_LastActivityAt_Id",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "Status", "LastActivityAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_SessionStartRequests_EnrollmentId_RequestKey",
                schema: "learning",
                table: "SessionStartRequests",
                columns: new[] { "EnrollmentId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SessionStartRequests_SessionId",
                schema: "learning",
                table: "SessionStartRequests",
                column: "SessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SessionStartRequests",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "Sessions",
                schema: "learning");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Lessons_CourseVersionId_Id",
                schema: "content",
                table: "Lessons");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_CourseVersionId",
                schema: "content",
                table: "Lessons",
                column: "CourseVersionId");
        }
    }
}
