using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmergencyCourseTakedown : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CourseVersionAccessBlocks",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RequestKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    BlockedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseVersionAccessBlocks", x => x.Id);
                    table.CheckConstraint("CK_CourseVersionAccessBlocks_Kind", "[Kind] = 'EmergencyTakedown'");
                    table.CheckConstraint("CK_CourseVersionAccessBlocks_Reason", "LEN([Reason]) BETWEEN 1 AND 1000");
                    table.CheckConstraint("CK_CourseVersionAccessBlocks_Utc", "DATEPART(TZOFFSET, [BlockedAt]) = 0");
                    table.ForeignKey(
                        name: "FK_CourseVersionAccessBlocks_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseVersionAccessBlocks_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseVersionAccessBlocks_ActorId",
                schema: "content",
                table: "CourseVersionAccessBlocks",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseVersionAccessBlocks_CourseVersionId",
                schema: "content",
                table: "CourseVersionAccessBlocks",
                column: "CourseVersionId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM content.CourseVersionAccessBlocks)
                    THROW 51073, 'Emergency course access blocks must be preserved.', 1;
                """);

            migrationBuilder.DropTable(
                name: "CourseVersionAccessBlocks",
                schema: "content");
        }
    }
}
