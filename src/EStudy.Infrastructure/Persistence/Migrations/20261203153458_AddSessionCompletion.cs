using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionCompletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AcknowledgedAt",
                schema: "learning",
                table: "SessionActivities",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AcknowledgmentExpectedRevision",
                schema: "learning",
                table: "SessionActivities",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AcknowledgmentKey",
                schema: "learning",
                table: "SessionActivities",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true,
                collation: "Latin1_General_100_BIN2");

            migrationBuilder.AddColumn<bool>(
                name: "RequiresAcknowledgment",
                schema: "learning",
                table: "SessionActivities",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresAcknowledgment",
                schema: "content",
                table: "ContentBlocks",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "SessionCompletions",
                schema: "learning",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExpectedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EarnedPoints = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    MaxPoints = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    ScorePercent = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Passed = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionCompletions", x => x.SessionId);
                    table.CheckConstraint("CK_SessionCompletions_Score", "[EarnedPoints] BETWEEN 0 AND [MaxPoints] AND (([MaxPoints] = 0 AND [ScorePercent] IS NULL AND [Passed] IS NULL) OR ([MaxPoints] > 0 AND [ScorePercent] IS NOT NULL AND [ScorePercent] BETWEEN 0 AND 100 AND [Passed] IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_SessionCompletions_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_SessionActivities_AcknowledgmentKey",
                schema: "learning",
                table: "SessionActivities",
                columns: new[] { "SessionId", "AcknowledgmentKey" },
                unique: true,
                filter: "[AcknowledgmentKey] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SessionActivities_Acknowledgment",
                schema: "learning",
                table: "SessionActivities",
                sql: "([RequiresAcknowledgment] = 0 OR [Type] = 'Instruction') AND (([AcknowledgedAt] IS NULL AND [AcknowledgmentKey] IS NULL AND [AcknowledgmentExpectedRevision] IS NULL) OR ([RequiresAcknowledgment] = 1 AND [AcknowledgedAt] IS NOT NULL AND [AcknowledgmentKey] IS NOT NULL AND [AcknowledgmentExpectedRevision] IS NOT NULL))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ContentBlocks_Acknowledgment",
                schema: "content",
                table: "ContentBlocks",
                sql: "[RequiresAcknowledgment] = 0 OR [Type] = 'Instruction'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SessionCompletions",
                schema: "learning");

            migrationBuilder.DropIndex(
                name: "UX_SessionActivities_AcknowledgmentKey",
                schema: "learning",
                table: "SessionActivities");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SessionActivities_Acknowledgment",
                schema: "learning",
                table: "SessionActivities");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ContentBlocks_Acknowledgment",
                schema: "content",
                table: "ContentBlocks");

            migrationBuilder.DropColumn(
                name: "AcknowledgedAt",
                schema: "learning",
                table: "SessionActivities");

            migrationBuilder.DropColumn(
                name: "AcknowledgmentExpectedRevision",
                schema: "learning",
                table: "SessionActivities");

            migrationBuilder.DropColumn(
                name: "AcknowledgmentKey",
                schema: "learning",
                table: "SessionActivities");

            migrationBuilder.DropColumn(
                name: "RequiresAcknowledgment",
                schema: "learning",
                table: "SessionActivities");

            migrationBuilder.DropColumn(
                name: "RequiresAcknowledgment",
                schema: "content",
                table: "ContentBlocks");
        }
    }
}
