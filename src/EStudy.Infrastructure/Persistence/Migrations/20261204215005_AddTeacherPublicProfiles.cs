using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherPublicProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_TeacherAccountLinks_TeacherId",
                schema: "identity",
                table: "TeacherAccountLinks",
                column: "TeacherId");

            migrationBuilder.CreateTable(
                name: "TeacherProfileSnapshots",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Introduction = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Specialties = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Experience = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Levels = table.Column<string>(type: "nvarchar(19)", maxLength: 19, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherProfileSnapshots", x => x.Id);
                    table.UniqueConstraint("AK_TeacherProfileSnapshots_ProfileId_Id", x => new { x.ProfileId, x.Id });
                    table.CheckConstraint("CK_TeacherProfileSnapshots_Outcome", "[Outcome] IN ('Approved','Rejected','Returned')");
                    table.ForeignKey(
                        name: "FK_TeacherProfileSnapshots_AspNetUsers_ReviewerId",
                        column: x => x.ReviewerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherPublicProfiles",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Introduction = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Specialties = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Experience = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Levels = table.Column<string>(type: "nvarchar(19)", maxLength: 19, nullable: false),
                    ReviewReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ApprovedSnapshotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VisibleEpoch = table.Column<long>(type: "bigint", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherPublicProfiles", x => x.Id);
                    table.CheckConstraint("CK_TeacherPublicProfiles_Status", "[Status] IN ('Draft','Pending','Approved','Rejected','Returned')");
                    table.CheckConstraint("CK_TeacherPublicProfiles_Visible", "[VisibleEpoch] IS NULL OR ([VisibleEpoch]>=0 AND [ApprovedSnapshotId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_TeacherPublicProfiles_TeacherAccountLinks_TeacherId",
                        column: x => x.TeacherId,
                        principalSchema: "identity",
                        principalTable: "TeacherAccountLinks",
                        principalColumn: "TeacherId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherPublicProfiles_TeacherProfileSnapshots_Id_ApprovedSnapshotId",
                        columns: x => new { x.Id, x.ApprovedSnapshotId },
                        principalSchema: "identity",
                        principalTable: "TeacherProfileSnapshots",
                        principalColumns: new[] { "ProfileId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherProfileSnapshots_ProfileId_SubmittedRevision",
                schema: "identity",
                table: "TeacherProfileSnapshots",
                columns: new[] { "ProfileId", "SubmittedRevision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherProfileSnapshots_ReviewerId",
                schema: "identity",
                table: "TeacherProfileSnapshots",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPublicProfiles_Id_ApprovedSnapshotId",
                schema: "identity",
                table: "TeacherPublicProfiles",
                columns: new[] { "Id", "ApprovedSnapshotId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPublicProfiles_Status_SubmittedAt_Id",
                schema: "identity",
                table: "TeacherPublicProfiles",
                columns: new[] { "Status", "SubmittedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPublicProfiles_TeacherId",
                schema: "identity",
                table: "TeacherPublicProfiles",
                column: "TeacherId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_TeacherProfileSnapshots_TeacherPublicProfiles_ProfileId",
                schema: "identity",
                table: "TeacherProfileSnapshots",
                column: "ProfileId",
                principalSchema: "identity",
                principalTable: "TeacherPublicProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [identity].[TeacherPublicProfiles]) OR EXISTS (SELECT 1 FROM [identity].[TeacherProfileSnapshots]) THROW 51088, 'Teacher profile history exists; use roll-forward remediation.', 1;");
            migrationBuilder.DropForeignKey(
                name: "FK_TeacherProfileSnapshots_TeacherPublicProfiles_ProfileId",
                schema: "identity",
                table: "TeacherProfileSnapshots");

            migrationBuilder.DropTable(
                name: "TeacherPublicProfiles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "TeacherProfileSnapshots",
                schema: "identity");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_TeacherAccountLinks_TeacherId",
                schema: "identity",
                table: "TeacherAccountLinks");
        }
    }
}
