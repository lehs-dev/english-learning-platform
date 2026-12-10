using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLinkedContributorProvenance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ContributorProvenanceComplete",
                schema: "content",
                table: "CourseVersions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_AccountStates_UserId_AccountKind",
                schema: "identity",
                table: "AccountStates",
                columns: new[] { "UserId", "AccountKind" });

            migrationBuilder.CreateTable(
                name: "CourseContributors",
                schema: "content",
                columns: table => new
                {
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseContributors", x => new { x.CourseVersionId, x.UserId });
                    table.ForeignKey(
                        name: "FK_CourseContributors_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseContributors_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseContributors_CourseVersions_OriginVersionId",
                        column: x => x.OriginVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherAccountLinks",
                schema: "identity",
                columns: table => new
                {
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerKind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    TeacherKind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherAccountLinks", x => x.LearnerId);
                    table.CheckConstraint("CK_TeacherAccountLinks_Kind", "[LearnerId] <> [TeacherId] AND [LearnerKind] = 'Learner' AND [TeacherKind] = 'Teacher'");
                    table.CheckConstraint("CK_TeacherAccountLinks_Utc", "DATEPART(TZOFFSET,[CreatedAt]) = 0");
                    table.ForeignKey(
                        name: "FK_TeacherAccountLinks_AccountStates_LearnerId_LearnerKind",
                        columns: x => new { x.LearnerId, x.LearnerKind },
                        principalSchema: "identity",
                        principalTable: "AccountStates",
                        principalColumns: new[] { "UserId", "AccountKind" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherAccountLinks_AccountStates_TeacherId_TeacherKind",
                        columns: x => new { x.TeacherId, x.TeacherKind },
                        principalSchema: "identity",
                        principalTable: "AccountStates",
                        principalColumns: new[] { "UserId", "AccountKind" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseContributors_OriginVersionId",
                schema: "content",
                table: "CourseContributors",
                column: "OriginVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseContributors_UserId",
                schema: "content",
                table: "CourseContributors",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAccountLinks_LearnerId_LearnerKind",
                schema: "identity",
                table: "TeacherAccountLinks",
                columns: new[] { "LearnerId", "LearnerKind" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAccountLinks_TeacherId",
                schema: "identity",
                table: "TeacherAccountLinks",
                column: "TeacherId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAccountLinks_TeacherId_TeacherKind",
                schema: "identity",
                table: "TeacherAccountLinks",
                columns: new[] { "TeacherId", "TeacherKind" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [identity].[TeacherAccountLinks]) OR EXISTS (SELECT 1 FROM content.CourseContributors) THROW 51086, 'Linked account or contributor history exists; use roll-forward remediation.', 1;");
            migrationBuilder.DropTable(
                name: "CourseContributors",
                schema: "content");

            migrationBuilder.DropTable(
                name: "TeacherAccountLinks",
                schema: "identity");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_AccountStates_UserId_AccountKind",
                schema: "identity",
                table: "AccountStates");

            migrationBuilder.DropColumn(
                name: "ContributorProvenanceComplete",
                schema: "content",
                table: "CourseVersions");
        }
    }
}
