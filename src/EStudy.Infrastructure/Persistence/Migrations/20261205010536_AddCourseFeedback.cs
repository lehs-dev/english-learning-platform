using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_LearningRelationships_Id_CourseVersionId",
                schema: "learning",
                table: "LearningRelationships",
                columns: new[] { "Id", "CourseVersionId" });

            migrationBuilder.CreateTable(
                name: "CourseReviews",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IntakeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseReviews", x => x.Id);
                    table.UniqueConstraint("AK_CourseReviews_Id_UserId_CourseId", x => new { x.Id, x.UserId, x.CourseId });
                    table.CheckConstraint("CK_CourseReviews_Body", "[Body] IS NULL OR LEN([Body]) BETWEEN 1 AND 2000");
                    table.CheckConstraint("CK_CourseReviews_Rating", "[Rating] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_CourseReviews_Time", "[UpdatedAt]>=[CreatedAt]");
                    table.ForeignKey(
                        name: "FK_CourseReviews_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseReviews_CourseVersions_CourseId_IntakeVersionId",
                        columns: x => new { x.CourseId, x.IntakeVersionId },
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumns: new[] { "CourseId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReportModeratorScopes",
                schema: "governance",
                columns: table => new
                {
                    ModeratorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnchorVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GrantedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GrantedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportModeratorScopes", x => new { x.ModeratorId, x.CourseId });
                    table.ForeignKey(
                        name: "FK_ReportModeratorScopes_AspNetUsers_GrantedBy",
                        column: x => x.GrantedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportModeratorScopes_AspNetUsers_ModeratorId",
                        column: x => x.ModeratorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportModeratorScopes_CourseVersions_CourseId_AnchorVersionId",
                        columns: x => new { x.CourseId, x.AnchorVersionId },
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumns: new[] { "CourseId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Reports",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReporterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TargetVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelationshipId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Kind = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RequestKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayloadHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    AssigneeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DecisionReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    InvestigatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reports", x => x.Id);
                    table.CheckConstraint("CK_Reports_Reason", "LEN([Reason]) BETWEEN 1 AND 2000");
                    table.CheckConstraint("CK_Reports_State", "([Stage]='Open' AND [AssigneeId] IS NULL AND [InvestigatedAt] IS NULL AND [ResolvedAt] IS NULL AND [DecisionReason] IS NULL AND [Outcome] IS NULL) OR ([Stage]='Assigned' AND [AssigneeId] IS NOT NULL AND [ResolvedAt] IS NULL AND [DecisionReason] IS NULL AND [Outcome] IS NULL) OR ([Stage] IN ('Resolved','Dismissed') AND [AssigneeId] IS NOT NULL AND [ResolvedAt] IS NOT NULL AND [ResolvedAt]>=[CreatedAt] AND [DecisionReason] IS NOT NULL AND [Outcome] IS NOT NULL AND LEN([DecisionReason]) BETWEEN 1 AND 2000 AND LEN([Outcome]) BETWEEN 1 AND 2000)");
                    table.CheckConstraint("CK_Reports_Target", "([Kind]='Course' AND [RelationshipId] IS NULL) OR ([Kind]='GuidedRelationship' AND [RelationshipId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Reports_AspNetUsers_AssigneeId",
                        column: x => x.AssigneeId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reports_AspNetUsers_ReporterId",
                        column: x => x.ReporterId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reports_CourseVersions_CourseId_TargetVersionId",
                        columns: x => new { x.CourseId, x.TargetVersionId },
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumns: new[] { "CourseId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reports_LearningRelationships_RelationshipId_TargetVersionId",
                        columns: x => new { x.RelationshipId, x.TargetVersionId },
                        principalSchema: "learning",
                        principalTable: "LearningRelationships",
                        principalColumns: new[] { "Id", "CourseVersionId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CourseReviewReceipts",
                schema: "governance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayloadHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseReviewReceipts", x => new { x.UserId, x.RequestKey });
                    table.ForeignKey(
                        name: "FK_CourseReviewReceipts_CourseReviews_ReviewId_UserId_CourseId",
                        columns: x => new { x.ReviewId, x.UserId, x.CourseId },
                        principalSchema: "governance",
                        principalTable: "CourseReviews",
                        principalColumns: new[] { "Id", "UserId", "CourseId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReportMutationReceipts",
                schema: "governance",
                columns: table => new
                {
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayloadHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportMutationReceipts", x => new { x.ActorId, x.RequestKey });
                    table.ForeignKey(
                        name: "FK_ReportMutationReceipts_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportMutationReceipts_Reports_ReportId",
                        column: x => x.ReportId,
                        principalSchema: "governance",
                        principalTable: "Reports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviewReceipts_ReviewId_UserId_CourseId",
                schema: "governance",
                table: "CourseReviewReceipts",
                columns: new[] { "ReviewId", "UserId", "CourseId" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviewReceipts_UserId_CreatedAt",
                schema: "governance",
                table: "CourseReviewReceipts",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviews_CourseId_IntakeVersionId",
                schema: "governance",
                table: "CourseReviews",
                columns: new[] { "CourseId", "IntakeVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviews_CourseId_Rating",
                schema: "governance",
                table: "CourseReviews",
                columns: new[] { "CourseId", "Rating" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviews_UserId_CourseId",
                schema: "governance",
                table: "CourseReviews",
                columns: new[] { "UserId", "CourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReportModeratorScopes_CourseId_AnchorVersionId",
                schema: "governance",
                table: "ReportModeratorScopes",
                columns: new[] { "CourseId", "AnchorVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReportModeratorScopes_GrantedBy",
                schema: "governance",
                table: "ReportModeratorScopes",
                column: "GrantedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ReportMutationReceipts_ReportId",
                schema: "governance",
                table: "ReportMutationReceipts",
                column: "ReportId");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_AssigneeId",
                schema: "governance",
                table: "Reports",
                column: "AssigneeId");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_CourseId_Stage_CreatedAt_Id",
                schema: "governance",
                table: "Reports",
                columns: new[] { "CourseId", "Stage", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Reports_CourseId_TargetVersionId",
                schema: "governance",
                table: "Reports",
                columns: new[] { "CourseId", "TargetVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Reports_RelationshipId_TargetVersionId",
                schema: "governance",
                table: "Reports",
                columns: new[] { "RelationshipId", "TargetVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Reports_ReporterId_CreatedAt",
                schema: "governance",
                table: "Reports",
                columns: new[] { "ReporterId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Reports_ReporterId_RequestKey",
                schema: "governance",
                table: "Reports",
                columns: new[] { "ReporterId", "RequestKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [governance].[CourseReviews]) OR EXISTS (SELECT 1 FROM [governance].[Reports]) OR EXISTS (SELECT 1 FROM [governance].[ReportModeratorScopes]) OR EXISTS (SELECT 1 FROM [governance].[CourseReviewReceipts]) OR EXISTS (SELECT 1 FROM [governance].[ReportMutationReceipts]) THROW 51000, 'Feedback or moderator history prevents downgrade.', 1;");

            migrationBuilder.DropTable(
                name: "CourseReviewReceipts",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "ReportModeratorScopes",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "ReportMutationReceipts",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "CourseReviews",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "Reports",
                schema: "governance");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_LearningRelationships_Id_CourseVersionId",
                schema: "learning",
                table: "LearningRelationships");
        }
    }
}
