using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class VocabularyBank : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "retention");

            migrationBuilder.CreateTable(
                name: "VocabularyEntries",
                schema: "retention",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LanguageCode = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false, collation: "Latin1_General_100_BIN2"),
                    NormalizedTerm = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Latin1_General_100_BIN2"),
                    SenseKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, collation: "Latin1_General_100_BIN2"),
                    DisplayTerm = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Meaning = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    PartOfSpeech = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Ipa = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Example = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    LicenseCode = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Attribution = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    LicenseEvidence = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    AudioUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AudioAccent = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    AudioSource = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AudioLicenseCode = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    AudioAttribution = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AudioLicenseEvidence = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RetiredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Rev = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyEntries", x => x.Id);
                    table.CheckConstraint("CK_VocabularyEntries_AudioRights", "([AudioUrl] IS NULL AND [AudioAccent] IS NULL AND [AudioSource] IS NULL AND [AudioLicenseCode] IS NULL AND [AudioAttribution] IS NULL AND [AudioLicenseEvidence] IS NULL) OR ([AudioUrl] IS NOT NULL AND [AudioUrl] LIKE '/api/v1/media/%' AND LEN([AudioUrl]) = 50 AND TRY_CONVERT(uniqueidentifier, SUBSTRING([AudioUrl],15,36)) IS NOT NULL AND [AudioAccent] IS NOT NULL AND LEN(LTRIM(RTRIM([AudioAccent]))) > 0 AND [AudioSource] IS NOT NULL AND LEN(LTRIM(RTRIM([AudioSource]))) > 0 AND [AudioLicenseCode] IS NOT NULL AND LEN(LTRIM(RTRIM([AudioLicenseCode]))) > 0 AND [AudioAttribution] IS NOT NULL AND LEN(LTRIM(RTRIM([AudioAttribution]))) > 0 AND [AudioLicenseEvidence] IS NOT NULL AND LEN(LTRIM(RTRIM([AudioLicenseEvidence]))) > 0)");
                    table.CheckConstraint("CK_VocabularyEntries_Rights", "LEN(LTRIM(RTRIM([Source]))) > 0 AND LEN(LTRIM(RTRIM([LicenseCode]))) > 0 AND LEN(LTRIM(RTRIM([Attribution]))) > 0 AND LEN(LTRIM(RTRIM([LicenseEvidence]))) > 0");
                });

            migrationBuilder.CreateTable(
                name: "LearnerVocabulary",
                schema: "retention",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Stage = table.Column<int>(type: "int", nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AddedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastReviewedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsSuspended = table.Column<bool>(type: "bit", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Rev = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearnerVocabulary", x => x.Id);
                    table.CheckConstraint("CK_LearnerVocabulary_Stage", "[Stage] BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_LearnerVocabulary_Utc", "DATEPART(TZOFFSET, [DueAt]) = 0 AND DATEPART(TZOFFSET, [AddedAt]) = 0 AND ([LastReviewedAt] IS NULL OR DATEPART(TZOFFSET, [LastReviewedAt]) = 0)");
                    table.ForeignKey(
                        name: "FK_LearnerVocabulary_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LearnerVocabulary_VocabularyEntries_EntryId",
                        column: x => x.EntryId,
                        principalSchema: "retention",
                        principalTable: "VocabularyEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LearnerVocabulary_EntryId",
                schema: "retention",
                table: "LearnerVocabulary",
                column: "EntryId");

            migrationBuilder.CreateIndex(
                name: "IX_LearnerVocabulary_UserId_IsSuspended_DueAt_Id",
                schema: "retention",
                table: "LearnerVocabulary",
                columns: new[] { "UserId", "IsSuspended", "DueAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "UX_LearnerVocabulary_UserId_EntryId",
                schema: "retention",
                table: "LearnerVocabulary",
                columns: new[] { "UserId", "EntryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyEntries_LanguageCode_NormalizedTerm_SenseKey",
                schema: "retention",
                table: "VocabularyEntries",
                columns: new[] { "LanguageCode", "NormalizedTerm", "SenseKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyEntries_NormalizedTerm",
                schema: "retention",
                table: "VocabularyEntries",
                column: "NormalizedTerm");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LearnerVocabulary",
                schema: "retention");

            migrationBuilder.DropTable(
                name: "VocabularyEntries",
                schema: "retention");
        }
    }
}
