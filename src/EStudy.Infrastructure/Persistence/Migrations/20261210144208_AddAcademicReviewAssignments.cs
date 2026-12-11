using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAcademicReviewAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AssignedReviewerId",
                schema: "content",
                table: "ReviewRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AssignmentRevision",
                schema: "content",
                table: "ReviewRequests",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HiddenOnResolution",
                schema: "academic",
                table: "DiscussionReports",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "InvestigationAt",
                schema: "academic",
                table: "DiscussionReports",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InvestigationNote",
                schema: "academic",
                table: "DiscussionReports",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ModeratorId",
                schema: "academic",
                table: "DiscussionReports",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_AssignedReviewerId",
                schema: "content",
                table: "ReviewRequests",
                column: "AssignedReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionReports_ModeratorId",
                schema: "academic",
                table: "DiscussionReports",
                column: "ModeratorId");

            migrationBuilder.AddForeignKey(
                name: "FK_DiscussionReports_AspNetUsers_ModeratorId",
                schema: "academic",
                table: "DiscussionReports",
                column: "ModeratorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReviewRequests_AspNetUsers_AssignedReviewerId",
                schema: "content",
                table: "ReviewRequests",
                column: "AssignedReviewerId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DiscussionReports_AspNetUsers_ModeratorId",
                schema: "academic",
                table: "DiscussionReports");

            migrationBuilder.DropForeignKey(
                name: "FK_ReviewRequests_AspNetUsers_AssignedReviewerId",
                schema: "content",
                table: "ReviewRequests");

            migrationBuilder.DropIndex(
                name: "IX_ReviewRequests_AssignedReviewerId",
                schema: "content",
                table: "ReviewRequests");

            migrationBuilder.DropIndex(
                name: "IX_DiscussionReports_ModeratorId",
                schema: "academic",
                table: "DiscussionReports");

            migrationBuilder.DropColumn(
                name: "AssignedReviewerId",
                schema: "content",
                table: "ReviewRequests");

            migrationBuilder.DropColumn(
                name: "AssignmentRevision",
                schema: "content",
                table: "ReviewRequests");

            migrationBuilder.DropColumn(
                name: "HiddenOnResolution",
                schema: "academic",
                table: "DiscussionReports");

            migrationBuilder.DropColumn(
                name: "InvestigationAt",
                schema: "academic",
                table: "DiscussionReports");

            migrationBuilder.DropColumn(
                name: "InvestigationNote",
                schema: "academic",
                table: "DiscussionReports");

            migrationBuilder.DropColumn(
                name: "ModeratorId",
                schema: "academic",
                table: "DiscussionReports");
        }
    }
}
