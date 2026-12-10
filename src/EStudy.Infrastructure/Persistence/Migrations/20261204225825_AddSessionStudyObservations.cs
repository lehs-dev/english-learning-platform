using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionStudyObservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SessionStudyObservations",
                schema: "engagement",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ObservedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionStudyObservations", x => new { x.SessionId, x.Revision });
                    table.CheckConstraint("CK_SessionStudyObservations_Range", "[StartUtc] < [EndUtc] AND [EndUtc] <= [ObservedAt] AND [EndUtc] <= DATEADD(second, 120, [StartUtc]) AND DATEPART(TZOFFSET, [StartUtc]) = 0 AND DATEPART(TZOFFSET, [EndUtc]) = 0 AND DATEPART(TZOFFSET, [ObservedAt]) = 0");
                    table.ForeignKey(
                        name: "FK_SessionStudyObservations_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM engagement.SessionStudyObservations) THROW 51000, 'Refusing to discard committed session observations.', 1;");
            migrationBuilder.DropTable(
                name: "SessionStudyObservations",
                schema: "engagement");
        }
    }
}
