using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseVersionPriceVnd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PriceVnd",
                schema: "content",
                table: "CourseVersions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_CourseVersions_PriceVnd",
                schema: "content",
                table: "CourseVersions",
                sql: "[PriceVnd] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CourseVersions_PriceVnd",
                schema: "content",
                table: "CourseVersions");

            migrationBuilder.DropColumn(
                name: "PriceVnd",
                schema: "content",
                table: "CourseVersions");
        }
    }
}
