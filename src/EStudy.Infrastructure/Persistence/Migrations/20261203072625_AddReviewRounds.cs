using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReviewRounds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LegacyReviewEvidence",
                schema: "content",
                columns: table => new
                {
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ReviewerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyReviewEvidence", x => x.CourseVersionId);
                    table.ForeignKey(
                        name: "FK_LegacyReviewEvidence_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReviewRequests",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Round = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    SubmittedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SubmittedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DecidedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewRequests", x => x.Id);
                    table.CheckConstraint("CK_ReviewRequests_Decision", "([Status] = 'Open' AND [DecidedAt] IS NULL AND [DecidedBy] IS NULL AND [Reason] IS NULL) OR ([Status] = 'Returned' AND [DecidedAt] IS NOT NULL AND [DecidedBy] IS NOT NULL AND [Reason] IS NOT NULL AND LEN([Reason]) > 0) OR ([Status] = 'Approved' AND [DecidedAt] IS NOT NULL AND [DecidedBy] IS NOT NULL AND [Reason] IS NULL)");
                    table.CheckConstraint("CK_ReviewRequests_Round", "[Round] >= 1");
                    table.ForeignKey(
                        name: "FK_ReviewRequests_AspNetUsers_DecidedBy",
                        column: x => x.DecidedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReviewRequests_AspNetUsers_SubmittedBy",
                        column: x => x.SubmittedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReviewRequests_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReviewSubmissionAudits",
                schema: "content",
                columns: table => new
                {
                    ReviewRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewSubmissionAudits", x => x.ReviewRequestId);
                    table.ForeignKey(
                        name: "FK_ReviewSubmissionAudits_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReviewSubmissionAudits_ReviewRequests_ReviewRequestId",
                        column: x => x.ReviewRequestId,
                        principalSchema: "content",
                        principalTable: "ReviewRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_CourseVersionId",
                schema: "content",
                table: "ReviewRequests",
                column: "CourseVersionId",
                unique: true,
                filter: "[DecidedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_CourseVersionId_Round",
                schema: "content",
                table: "ReviewRequests",
                columns: new[] { "CourseVersionId", "Round" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_DecidedBy",
                schema: "content",
                table: "ReviewRequests",
                column: "DecidedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_Status_SubmittedAt_Id",
                schema: "content",
                table: "ReviewRequests",
                columns: new[] { "Status", "SubmittedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_SubmittedBy",
                schema: "content",
                table: "ReviewRequests",
                column: "SubmittedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewSubmissionAudits_ActorId",
                schema: "content",
                table: "ReviewSubmissionAudits",
                column: "ActorId");
            // Snapshot only evidence that M0 actually stored. PublishedAt is
            // not a submit timestamp; do not invent actors, rounds or decisions.
            migrationBuilder.Sql("""
                INSERT INTO content.LegacyReviewEvidence
                    (CourseVersionId, AuthorId, Status, ReviewerId, ReviewNote, PublishedAt, Revision)
                SELECT Id, AuthorId, Status, ReviewerId, ReviewNote, PublishedAt, Revision
                FROM content.CourseVersions
                WHERE Status <> N'Draft';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LegacyReviewEvidence",
                schema: "content");

            migrationBuilder.DropTable(
                name: "ReviewSubmissionAudits",
                schema: "content");

            migrationBuilder.DropTable(
                name: "ReviewRequests",
                schema: "content");
        }
    }
}
