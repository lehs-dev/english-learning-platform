using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReviewLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReviewLogs",
                schema: "retention",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerVocabularyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    PayloadHash = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    Rating = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false, collation: "Latin1_General_100_BIN2"),
                    WasDue = table.Column<bool>(type: "bit", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    PreviousStage = table.Column<int>(type: "int", nullable: false),
                    PreviousDueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    NextStage = table.Column<int>(type: "int", nullable: false),
                    NextDueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewLogs", x => x.Id);
                    table.CheckConstraint("CK_ReviewLogs_Due", "[NextDueAt] >= [ReviewedAt] AND (([WasDue] = 1 AND [PreviousDueAt] <= [ReviewedAt]) OR ([WasDue] = 0 AND [PreviousDueAt] > [ReviewedAt]))");
                    table.CheckConstraint("CK_ReviewLogs_Rating", "[Rating] IN ('Again','Hard','Good','Easy')");
                    table.CheckConstraint("CK_ReviewLogs_Stages", "[PreviousStage] BETWEEN 0 AND 6 AND [NextStage] BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_ReviewLogs_Utc", "DATEPART(TZOFFSET, [PreviousDueAt]) = 0 AND DATEPART(TZOFFSET, [NextDueAt]) = 0 AND DATEPART(TZOFFSET, [ReviewedAt]) = 0");
                    table.ForeignKey(
                        name: "FK_ReviewLogs_LearnerVocabulary_LearnerVocabularyId",
                        column: x => x.LearnerVocabularyId,
                        principalSchema: "retention",
                        principalTable: "LearnerVocabulary",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReviewLogs_LearnerVocabularyId_ReviewedAt_Id",
                schema: "retention",
                table: "ReviewLogs",
                columns: new[] { "LearnerVocabularyId", "ReviewedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "UX_ReviewLogs_Item_RequestKey",
                schema: "retention",
                table: "ReviewLogs",
                columns: new[] { "LearnerVocabularyId", "RequestKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReviewLogs",
                schema: "retention");
        }
    }
}
