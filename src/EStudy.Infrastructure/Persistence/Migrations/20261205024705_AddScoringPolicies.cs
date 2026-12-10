using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddScoringPolicies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ops");

            migrationBuilder.DropCheckConstraint("CK_Sessions_Threshold", "Sessions", "learning");

            migrationBuilder.AlterColumn<decimal>(
                name: "EffectivePassThreshold",
                schema: "learning",
                table: "Sessions",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AddCheckConstraint("CK_Sessions_Threshold", "Sessions", "[EffectivePassThreshold] >= 0 AND [EffectivePassThreshold] <= 100", "learning");

            migrationBuilder.AddColumn<Guid>(
                name: "ScorePolicyId",
                schema: "learning",
                table: "Sessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PassThresholdOverride",
                schema: "content",
                table: "Lessons",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PassThresholdOverride",
                schema: "content",
                table: "CourseVersions",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PolicyVersions",
                schema: "ops",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PolicyType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    SchemaVersion = table.Column<int>(type: "int", nullable: false),
                    PassThreshold = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ApprovedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EffectiveAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RetiredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PolicyVersions", x => x.Id);
                    table.CheckConstraint("CK_PolicyVersions_Origin", "([VersionNumber] = 1 AND [CreatedBy] IS NULL AND [ApprovedBy] IS NULL AND [PassThreshold] = 80 AND [Status] IN ('Active','Retired')) OR ([VersionNumber] > 1 AND [CreatedBy] IS NOT NULL AND ([Status] = 'Draft' OR [ApprovedBy] IS NOT NULL))");
                    table.CheckConstraint("CK_PolicyVersions_Schema", "[PolicyType] = 'GlobalScoringThreshold' AND [SchemaVersion] = 1 AND [VersionNumber] >= 1");
                    table.CheckConstraint("CK_PolicyVersions_State", "([Status] = 'Draft' AND [ApprovedAt] IS NULL AND [ApprovedBy] IS NULL AND [EffectiveAt] IS NULL AND [RetiredAt] IS NULL) OR ([Status] = 'Approved' AND [ApprovedAt] >= [CreatedAt] AND [ApprovedAt] IS NOT NULL AND [EffectiveAt] IS NULL AND [RetiredAt] IS NULL) OR ([Status] = 'Active' AND [ApprovedAt] IS NOT NULL AND [EffectiveAt] IS NOT NULL AND [ApprovedAt] >= [CreatedAt] AND [EffectiveAt] >= [ApprovedAt] AND [RetiredAt] IS NULL) OR ([Status] = 'Retired' AND [ApprovedAt] IS NOT NULL AND [EffectiveAt] IS NOT NULL AND [RetiredAt] IS NOT NULL AND [ApprovedAt] >= [CreatedAt] AND [EffectiveAt] >= [ApprovedAt] AND [RetiredAt] >= [EffectiveAt])");
                    table.CheckConstraint("CK_PolicyVersions_Threshold", "[PassThreshold] BETWEEN 0 AND 100");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_ScorePolicyId",
                schema: "learning",
                table: "Sessions",
                column: "ScorePolicyId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Lessons_Threshold",
                schema: "content",
                table: "Lessons",
                sql: "[PassThresholdOverride] BETWEEN 0 AND 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CourseVersions_Threshold",
                schema: "content",
                table: "CourseVersions",
                sql: "[PassThresholdOverride] BETWEEN 0 AND 100");

            migrationBuilder.CreateIndex(
                name: "IX_PolicyVersions_PolicyType",
                schema: "ops",
                table: "PolicyVersions",
                column: "PolicyType",
                unique: true,
                filter: "[Status] = 'Active'");

            migrationBuilder.CreateIndex(
                name: "IX_PolicyVersions_PolicyType_VersionNumber",
                schema: "ops",
                table: "PolicyVersions",
                columns: new[] { "PolicyType", "VersionNumber" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Sessions_PolicyVersions_ScorePolicyId",
                schema: "learning",
                table: "Sessions",
                column: "ScorePolicyId",
                principalSchema: "ops",
                principalTable: "PolicyVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Explicit system baseline at migration time, not retrospective attribution.
            // Existing sessions retain their historical threshold and null policy ID.
            migrationBuilder.Sql("""
                DECLARE @now datetimeoffset = TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00');
                INSERT ops.PolicyVersions (Id,PolicyType,VersionNumber,SchemaVersion,PassThreshold,Status,CreatedBy,CreatedAt,ApprovedBy,ApprovedAt,EffectiveAt,RetiredAt,Revision)
                VALUES ('86df126a-470f-4d41-9a40-14c5a088ab17','GlobalScoringThreshold',1,1,80,'Active',NULL,@now,NULL,@now,@now,NULL,NEWID());
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM learning.Sessions WHERE ScorePolicyId IS NOT NULL OR EffectivePassThreshold <> ROUND(EffectivePassThreshold,2))
                    OR EXISTS (SELECT 1 FROM content.CourseVersions WHERE PassThresholdOverride IS NOT NULL)
                    OR EXISTS (SELECT 1 FROM content.Lessons WHERE PassThresholdOverride IS NOT NULL)
                    OR EXISTS (SELECT 1 FROM ops.PolicyVersions WHERE VersionNumber <> 1 OR Status <> 'Active')
                    THROW 51077, 'Downgrade would erase scoring policy or pinned history.', 1;
                """);
            migrationBuilder.DropCheckConstraint("CK_Sessions_Threshold", "Sessions", "learning");
            migrationBuilder.DropForeignKey(
                name: "FK_Sessions_PolicyVersions_ScorePolicyId",
                schema: "learning",
                table: "Sessions");

            migrationBuilder.DropTable(
                name: "PolicyVersions",
                schema: "ops");

            migrationBuilder.DropIndex(
                name: "IX_Sessions_ScorePolicyId",
                schema: "learning",
                table: "Sessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Lessons_Threshold",
                schema: "content",
                table: "Lessons");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CourseVersions_Threshold",
                schema: "content",
                table: "CourseVersions");

            migrationBuilder.DropColumn(
                name: "ScorePolicyId",
                schema: "learning",
                table: "Sessions");

            migrationBuilder.DropColumn(
                name: "PassThresholdOverride",
                schema: "content",
                table: "Lessons");

            migrationBuilder.DropColumn(
                name: "PassThresholdOverride",
                schema: "content",
                table: "CourseVersions");

            migrationBuilder.AlterColumn<decimal>(
                name: "EffectivePassThreshold",
                schema: "learning",
                table: "Sessions",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(9,6)",
                oldPrecision: 9,
                oldScale: 6);

            migrationBuilder.AddCheckConstraint("CK_Sessions_Threshold", "Sessions", "[EffectivePassThreshold] >= 0 AND [EffectivePassThreshold] <= 100", "learning");
        }
    }
}
