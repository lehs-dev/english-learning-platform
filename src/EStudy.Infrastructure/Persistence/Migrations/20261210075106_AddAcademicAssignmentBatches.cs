using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAcademicAssignmentBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BatchId",
                schema: "academic",
                table: "Assignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Feedback",
                schema: "academic",
                table: "Assignments",
                type: "nvarchar(1200)",
                maxLength: 1200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LessonId",
                schema: "academic",
                table: "Assignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PassPercent",
                schema: "academic",
                table: "Assignments",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Revision",
                schema: "academic",
                table: "Assignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RevokedAt",
                schema: "academic",
                table: "Assignments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AssignmentBatches",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssignmentBatches_AspNetUsers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_BatchId_LearnerId_ActivityId",
                schema: "academic",
                table: "Assignments",
                columns: new[] { "BatchId", "LearnerId", "ActivityId" },
                unique: true,
                filter: "[BatchId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_LessonId",
                schema: "academic",
                table: "Assignments",
                column: "LessonId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AcademicAssignments_PassPercent",
                schema: "academic",
                table: "Assignments",
                sql: "[PassPercent] > 0 AND [PassPercent] <= 100");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentBatches_TeacherId",
                schema: "academic",
                table: "AssignmentBatches",
                column: "TeacherId");

            migrationBuilder.AddForeignKey(
                name: "FK_Assignments_AssignmentBatches_BatchId",
                schema: "academic",
                table: "Assignments",
                column: "BatchId",
                principalSchema: "academic",
                principalTable: "AssignmentBatches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Assignments_Lessons_LessonId",
                schema: "academic",
                table: "Assignments",
                column: "LessonId",
                principalSchema: "content",
                principalTable: "Lessons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Assignments_AssignmentBatches_BatchId",
                schema: "academic",
                table: "Assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_Assignments_Lessons_LessonId",
                schema: "academic",
                table: "Assignments");

            migrationBuilder.DropTable(
                name: "AssignmentBatches",
                schema: "academic");

            migrationBuilder.DropIndex(
                name: "IX_Assignments_BatchId_LearnerId_ActivityId",
                schema: "academic",
                table: "Assignments");

            migrationBuilder.DropIndex(
                name: "IX_Assignments_LessonId",
                schema: "academic",
                table: "Assignments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AcademicAssignments_PassPercent",
                schema: "academic",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "BatchId",
                schema: "academic",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "Feedback",
                schema: "academic",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "LessonId",
                schema: "academic",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "PassPercent",
                schema: "academic",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "Revision",
                schema: "academic",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "RevokedAt",
                schema: "academic",
                table: "Assignments");
        }
    }
}
