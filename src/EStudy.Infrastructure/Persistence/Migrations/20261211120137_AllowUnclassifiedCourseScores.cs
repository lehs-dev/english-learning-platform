using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowUnclassifiedCourseScores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SessionCompletions_Score",
                schema: "learning",
                table: "SessionCompletions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SessionCompletions_Score",
                schema: "learning",
                table: "SessionCompletions",
                sql: "[EarnedPoints] BETWEEN 0 AND [MaxPoints] AND (([MaxPoints] = 0 AND [ScorePercent] IS NULL AND [Passed] IS NULL) OR ([MaxPoints] > 0 AND [ScorePercent] IS NOT NULL AND [ScorePercent] BETWEEN 0 AND 100))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SessionCompletions_Score",
                schema: "learning",
                table: "SessionCompletions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SessionCompletions_Score",
                schema: "learning",
                table: "SessionCompletions",
                sql: "[EarnedPoints] BETWEEN 0 AND [MaxPoints] AND (([MaxPoints] = 0 AND [ScorePercent] IS NULL AND [Passed] IS NULL) OR ([MaxPoints] > 0 AND [ScorePercent] IS NOT NULL AND [ScorePercent] BETWEEN 0 AND 100 AND [Passed] IS NOT NULL))");
        }
    }
}
