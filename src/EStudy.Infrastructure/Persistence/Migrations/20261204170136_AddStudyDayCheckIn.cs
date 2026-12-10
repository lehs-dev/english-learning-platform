using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStudyDayCheckIn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CheckedInAt",
                schema: "engagement",
                table: "StudyDays",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudyDays_CheckIn",
                schema: "engagement",
                table: "StudyDays",
                sql: "[CheckedInAt] IS NULL OR ([CheckedInAt] >= [StartUtc] AND [CheckedInAt] < [EndUtc] AND DATEPART(TZOFFSET, [CheckedInAt]) = 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [engagement].[StudyDays] WHERE [CheckedInAt] IS NOT NULL) THROW 51083, 'Check-in facts exist; use roll-forward remediation.', 1;");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudyDays_CheckIn",
                schema: "engagement",
                table: "StudyDays");

            migrationBuilder.DropColumn(
                name: "CheckedInAt",
                schema: "engagement",
                table: "StudyDays");
        }
    }
}
