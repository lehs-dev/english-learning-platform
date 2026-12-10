using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCoursePublications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_CourseVersions_CourseId_Id",
                schema: "content",
                table: "CourseVersions",
                columns: new[] { "CourseId", "Id" });

            migrationBuilder.CreateTable(
                name: "Publications",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PublisherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Provenance = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Publications", x => x.Id);
                    table.CheckConstraint("CK_Publications_Provenance", "([Provenance] = 'Tracked' AND [PublisherId] IS NOT NULL AND [PublishedAt] IS NOT NULL) OR ([Provenance] = 'LegacyStatus' AND [PublisherId] IS NULL)");
                    table.CheckConstraint("CK_Publications_Time", "[EndedAt] IS NULL OR [PublishedAt] IS NULL OR [EndedAt] >= [PublishedAt]");
                    table.ForeignKey(
                        name: "FK_Publications_AspNetUsers_PublisherId",
                        column: x => x.PublisherId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Publications_CourseVersions_CourseId_CourseVersionId",
                        columns: x => new { x.CourseId, x.CourseVersionId },
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumns: new[] { "CourseId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Publications_CourseId_CourseVersionId",
                schema: "content",
                table: "Publications",
                columns: new[] { "CourseId", "CourseVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Publications_CourseVersionId",
                schema: "content",
                table: "Publications",
                column: "CourseVersionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Publications_PublisherId",
                schema: "content",
                table: "Publications",
                column: "PublisherId");

            migrationBuilder.CreateIndex(
                name: "UX_Publications_ActiveCourse",
                schema: "content",
                table: "Publications",
                column: "CourseId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.Sql("""
                EXEC(N'
                    IF EXISTS (
                        SELECT CourseId FROM content.CourseVersions WHERE Status = ''Published''
                        GROUP BY CourseId HAVING COUNT(*) > 1
                    ) OR EXISTS (
                        SELECT 1 FROM content.CourseVersions WHERE Status = ''Published''
                            AND CourseId = ''00000000-0000-0000-0000-000000000000''
                    )
                        THROW 51061, ''Resolve ambiguous historical course publications before migrating.'', 1;

                    INSERT content.Publications (Id, CourseId, CourseVersionId, PublisherId, PublishedAt, Provenance)
                    SELECT NEWID(), version.CourseId, version.Id, witness.ActorId, version.PublishedAt,
                        CASE WHEN witness.ActorId IS NULL THEN ''LegacyStatus'' ELSE ''Tracked'' END
                    FROM content.CourseVersions version
                    OUTER APPLY (
                        SELECT candidate.ActorId
                        FROM (
                            SELECT audit.ActorId, COUNT_BIG(*) OVER () AS Matches
                            FROM governance.AuditLogs audit
                            WHERE audit.Action = ''content.publish'' AND audit.Outcome = ''Succeeded''
                                AND audit.TargetType = ''CourseVersion'' AND audit.TargetId = version.Id
                                AND audit.ActorId IS NOT NULL AND audit.OccurredAt = version.PublishedAt
                                AND TRY_CONVERT(uniqueidentifier, audit.CorrelationId) = version.Revision
                                AND TRY_CONVERT(uniqueidentifier, JSON_VALUE(audit.SafeDetails, ''$.revision'')) = version.Revision
                        ) candidate
                        WHERE candidate.Matches = 1
                    ) witness
                    WHERE version.Status = ''Published'';
                ');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC(N'
                    IF EXISTS (SELECT 1 FROM content.Publications WHERE EndedAt IS NOT NULL)
                        THROW 51063, ''Downgrade would re-expose superseded course versions.'', 1;
                ');
                """);

            migrationBuilder.DropTable(
                name: "Publications",
                schema: "content");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_CourseVersions_CourseId_Id",
                schema: "content",
                table: "CourseVersions");
        }
    }
}
