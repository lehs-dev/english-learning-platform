using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherPartnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_TeacherAccountLinks_LearnerId_TeacherId",
                schema: "identity",
                table: "TeacherAccountLinks",
                columns: new[] { "LearnerId", "TeacherId" });

            migrationBuilder.CreateTable(
                name: "TeacherActivationGrants",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IssuedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IssuedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ConsumedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ConsumedRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherActivationGrants", x => x.Id);
                    table.CheckConstraint("CK_TeacherActivationGrants_Expiry", "[ExpiresAt] = DATEADD(hour,72,[IssuedAt])");
                    table.CheckConstraint("CK_TeacherActivationGrants_Terminal", "(([ConsumedAt] IS NULL AND [ConsumedRequestId] IS NULL) OR ([ConsumedAt] IS NOT NULL AND [ConsumedRequestId] IS NOT NULL AND [ConsumedAt] >= [IssuedAt] AND [ConsumedAt] < [ExpiresAt] AND [RevokedAt] IS NULL)) AND ([RevokedAt] IS NULL OR [RevokedAt] >= [IssuedAt])");
                    table.ForeignKey(
                        name: "FK_TeacherActivationGrants_AspNetUsers_IssuedBy",
                        column: x => x.IssuedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherActivationGrants_TeacherAccountLinks_LearnerId_TeacherId",
                        columns: x => new { x.LearnerId, x.TeacherId },
                        principalSchema: "identity",
                        principalTable: "TeacherAccountLinks",
                        principalColumns: new[] { "LearnerId", "TeacherId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherDecisionReceipts",
                schema: "identity",
                columns: table => new
                {
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpectedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherDecisionReceipts", x => x.ApplicationId);
                    table.CheckConstraint("CK_TeacherDecisionReceipts_Revision", "[ExpectedRevision] <> [Revision]");
                    table.ForeignKey(
                        name: "FK_TeacherDecisionReceipts_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherDecisionReceipts_AspNetUsers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherDecisionReceipts_TeacherApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "identity",
                        principalTable: "TeacherApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherPartnershipNotices",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherPartnershipNotices", x => x.Id);
                    table.CheckConstraint("CK_TeacherPartnershipNotices_Kind", "[Kind] IN ('Rejected','Approved','Reissued','Activated')");
                    table.ForeignKey(
                        name: "FK_TeacherPartnershipNotices_TeacherApplications_ApplicationId_LearnerId",
                        columns: x => new { x.ApplicationId, x.LearnerId },
                        principalSchema: "identity",
                        principalTable: "TeacherApplications",
                        principalColumns: new[] { "Id", "ApplicantLearnerId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherActivationGrants_ConsumedRequestId",
                schema: "identity",
                table: "TeacherActivationGrants",
                column: "ConsumedRequestId",
                unique: true,
                filter: "[ConsumedRequestId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherActivationGrants_IssuedBy",
                schema: "identity",
                table: "TeacherActivationGrants",
                column: "IssuedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherActivationGrants_LearnerId_TeacherId",
                schema: "identity",
                table: "TeacherActivationGrants",
                columns: new[] { "LearnerId", "TeacherId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherActivationGrants_TeacherId",
                schema: "identity",
                table: "TeacherActivationGrants",
                column: "TeacherId",
                unique: true,
                filter: "[ConsumedAt] IS NULL AND [RevokedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherDecisionReceipts_ActorId",
                schema: "identity",
                table: "TeacherDecisionReceipts",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherDecisionReceipts_RequestId",
                schema: "identity",
                table: "TeacherDecisionReceipts",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherDecisionReceipts_TeacherId",
                schema: "identity",
                table: "TeacherDecisionReceipts",
                column: "TeacherId",
                unique: true,
                filter: "[TeacherId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPartnershipNotices_ApplicationId_LearnerId",
                schema: "identity",
                table: "TeacherPartnershipNotices",
                columns: new[] { "ApplicationId", "LearnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPartnershipNotices_LearnerId_OccurredAt_Id",
                schema: "identity",
                table: "TeacherPartnershipNotices",
                columns: new[] { "LearnerId", "OccurredAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM identity.TeacherDecisionReceipts) OR EXISTS (SELECT 1 FROM identity.TeacherActivationGrants) OR EXISTS (SELECT 1 FROM identity.TeacherPartnershipNotices) THROW 51000, 'Teacher partnership data must be preserved.', 1;");
            migrationBuilder.DropTable(
                name: "TeacherActivationGrants",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "TeacherDecisionReceipts",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "TeacherPartnershipNotices",
                schema: "identity");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_TeacherAccountLinks_LearnerId_TeacherId",
                schema: "identity",
                table: "TeacherAccountLinks");
        }
    }
}
