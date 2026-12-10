using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowPartialQuizScores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AnswerSubmissions_Points",
                schema: "learning",
                table: "AnswerSubmissions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnswerSubmissions_Points",
                schema: "learning",
                table: "AnswerSubmissions",
                sql: "[MaxPoints] BETWEEN 1 AND 100 AND (([IsCorrect] = 1 AND [Revealed] = 0 AND [EarnedPoints] = [MaxPoints]) OR (([IsCorrect] = 0 OR [Revealed] = 1) AND [EarnedPoints] = 0) OR ([EvaluatorVersion] = 'quiz/1' AND [IsCorrect] = 0 AND [Revealed] = 0 AND [EarnedPoints] > 0 AND [EarnedPoints] < [MaxPoints]))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AnswerSubmissions_Points",
                schema: "learning",
                table: "AnswerSubmissions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AnswerSubmissions_Points",
                schema: "learning",
                table: "AnswerSubmissions",
                sql: "[MaxPoints] BETWEEN 1 AND 100 AND (([IsCorrect] = 1 AND [Revealed] = 0 AND [EarnedPoints] = [MaxPoints]) OR (([IsCorrect] = 0 OR [Revealed] = 1) AND [EarnedPoints] = 0))");
        }
    }
}
