using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherApplications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TeacherApplications",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicantLearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FullName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Bio = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    TeachingExperience = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Motivation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    QualificationSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Rev = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DecidedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DecisionReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherApplications", x => x.Id);
                    table.UniqueConstraint("AK_TeacherApplications_Id_ApplicantLearnerId", x => new { x.Id, x.ApplicantLearnerId });
                    table.CheckConstraint("CK_TeacherApplications_Decision", "[DecidedBy] IS NULL OR ([DecidedBy] <> [ApplicantLearnerId] AND [DecidedAt] >= [SubmittedAt])");
                    table.CheckConstraint("CK_TeacherApplications_Lineage", "[PreviousApplicationId] IS NULL OR [PreviousApplicationId] <> [Id]");
                    table.CheckConstraint("CK_TeacherApplications_Status", "([Status] = 'Pending' AND [DecidedBy] IS NULL AND [DecidedAt] IS NULL AND [DecisionReason] IS NULL) OR ([Status] = 'Rejected' AND [DecidedBy] IS NOT NULL AND [DecidedAt] IS NOT NULL AND LEN([DecisionReason]) > 0 AND [DecisionReason] IS NOT NULL) OR ([Status] = 'Approved' AND [DecidedBy] IS NOT NULL AND [DecidedAt] IS NOT NULL AND [DecisionReason] IS NULL)");
                    table.ForeignKey(
                        name: "FK_TeacherApplications_AspNetUsers_ApplicantLearnerId",
                        column: x => x.ApplicantLearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherApplications_AspNetUsers_DecidedBy",
                        column: x => x.DecidedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherApplications_TeacherApplications_PreviousApplicationId_ApplicantLearnerId",
                        columns: x => new { x.PreviousApplicationId, x.ApplicantLearnerId },
                        principalSchema: "identity",
                        principalTable: "TeacherApplications",
                        principalColumns: new[] { "Id", "ApplicantLearnerId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_ApplicantLearnerId",
                schema: "identity",
                table: "TeacherApplications",
                column: "ApplicantLearnerId",
                unique: true,
                filter: "[Status] = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_ApplicantLearnerId_PreviousApplicationId",
                schema: "identity",
                table: "TeacherApplications",
                columns: new[] { "ApplicantLearnerId", "PreviousApplicationId" },
                unique: true,
                filter: "[PreviousApplicationId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_DecidedBy",
                schema: "identity",
                table: "TeacherApplications",
                column: "DecidedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_OneRoot",
                schema: "identity",
                table: "TeacherApplications",
                columns: new[] { "ApplicantLearnerId", "PreviousApplicationId" },
                unique: true,
                filter: "[PreviousApplicationId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_PreviousApplicationId_ApplicantLearnerId",
                schema: "identity",
                table: "TeacherApplications",
                columns: new[] { "PreviousApplicationId", "ApplicantLearnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_Status_SubmittedAt_Id",
                schema: "identity",
                table: "TeacherApplications",
                columns: new[] { "Status", "SubmittedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [identity].[TeacherApplications]) THROW 51082, 'Teacher applications exist; use roll-forward remediation.', 1;");

            migrationBuilder.DropTable(
                name: "TeacherApplications",
                schema: "identity");
        }
    }
}
