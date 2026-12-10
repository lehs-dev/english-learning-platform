using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherAnalyticsSeals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TeacherAnalyticsSeals",
                schema: "content",
                columns: table => new
                {
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodStartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SealedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SealedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompletionRatePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    ErrorRatePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherAnalyticsSeals", x => new { x.CourseVersionId, x.PeriodStartUtc });
                    table.CheckConstraint("CK_TeacherAnalyticsSeals_ClosedMonth", "DATEPART(TZOFFSET,[PeriodStartUtc])=0 AND DAY([PeriodStartUtc])=1 AND CONVERT(time,[PeriodStartUtc])='00:00:00' AND [SealedAt]>=DATEADD(month,1,[PeriodStartUtc])");
                    table.CheckConstraint("CK_TeacherAnalyticsSeals_Rates", "([CompletionRatePercent] IS NULL AND [ErrorRatePercent] IS NULL) OR ([CompletionRatePercent] IS NOT NULL AND [ErrorRatePercent] IS NOT NULL AND [CompletionRatePercent] BETWEEN 0 AND 100 AND [ErrorRatePercent] BETWEEN 0 AND 100)");
                    table.ForeignKey(
                        name: "FK_TeacherAnalyticsSeals_AspNetUsers_SealedBy",
                        column: x => x.SealedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherAnalyticsSeals_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAnalyticsSeals_SealedBy",
                schema: "content",
                table: "TeacherAnalyticsSeals",
                column: "SealedBy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM content.TeacherAnalyticsSeals) THROW 51000, 'Immutable cohort seals prevent destructive downgrade.', 1;");
            migrationBuilder.DropTable(
                name: "TeacherAnalyticsSeals",
                schema: "content");
        }
    }
}
