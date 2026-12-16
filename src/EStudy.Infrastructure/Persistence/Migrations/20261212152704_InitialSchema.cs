using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF EXISTS (SELECT 1 FROM [__EFMigrationsHistory])
                    THROW 51090, 'InitialSchema requires a fresh database. Keep existing development data on its previous code revision or create a new database.', 1;
                """
            );

            migrationBuilder.EnsureSchema(
                name: "identity");

            migrationBuilder.EnsureSchema(
                name: "governance");

            migrationBuilder.EnsureSchema(
                name: "learning");

            migrationBuilder.EnsureSchema(
                name: "academic");

            migrationBuilder.EnsureSchema(
                name: "content");

            migrationBuilder.EnsureSchema(
                name: "engagement");

            migrationBuilder.EnsureSchema(
                name: "retention");

            migrationBuilder.EnsureSchema(
                name: "ops");

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CourseVersions",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BasedOnVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContributorProvenanceComplete = table.Column<bool>(type: "bit", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Level = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    PriceVnd = table.Column<int>(type: "int", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Objective = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ReviewNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReviewerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ArchivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PassThresholdOverride = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseVersions", x => x.Id);
                    table.UniqueConstraint("AK_CourseVersions_CourseId_Id", x => new { x.CourseId, x.Id });
                    table.CheckConstraint("CK_CourseVersions_PriceVnd", "[PriceVnd] >= 0");
                    table.CheckConstraint("CK_CourseVersions_Threshold", "[PassThresholdOverride] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_CourseVersions_CourseVersions_CourseId_BasedOnVersionId",
                        columns: x => new { x.CourseId, x.BasedOnVersionId },
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumns: new[] { "CourseId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CurriculumVersions",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PathId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Level = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumVersions", x => x.Id);
                    table.CheckConstraint("CK_CurriculumVersions_Number", "[Number] > 0");
                });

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

            migrationBuilder.CreateTable(
                name: "Site",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Announcement = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Site", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TeacherProfileAvatars",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherProfileAvatars", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Topics",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Topics", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyCollections",
                schema: "retention",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyCollections", x => x.Id);
                });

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
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RoleStates",
                schema: "identity",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ArchivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoleStates", x => x.RoleId);
                    table.ForeignKey(
                        name: "FK_RoleStates_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AccountGovernanceStates",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorizationEpoch = table.Column<long>(type: "bigint", nullable: false),
                    AllLearners = table.Column<bool>(type: "bit", nullable: false),
                    AllTeachers = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountGovernanceStates", x => x.UserId);
                    table.CheckConstraint("CK_AccountGovernanceStates_Epoch", "[AuthorizationEpoch] >= 0");
                    table.ForeignKey(
                        name: "FK_AccountGovernanceStates_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AccountStates",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    AccountKind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ActivationState = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ActivatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsSuspended = table.Column<bool>(type: "bit", nullable: false),
                    SuspendedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SuspendedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Rev = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountStates", x => x.UserId);
                    table.UniqueConstraint("AK_AccountStates_UserId_AccountKind", x => new { x.UserId, x.AccountKind });
                    table.CheckConstraint("CK_AccountStates_Activation", "([ActivationState] = 'Active' AND [ActivatedAt] IS NOT NULL) OR ([ActivationState] = 'PendingActivation' AND [ActivatedAt] IS NULL)");
                    table.CheckConstraint("CK_AccountStates_Kind", "[AccountKind] IN ('Learner','Teacher','Admin')");
                    table.CheckConstraint("CK_AccountStates_Suspension", "[IsSuspended] = 0 OR ([SuspendedAt] IS NOT NULL AND [Reason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_AccountStates_AspNetUsers_SuspendedBy",
                        column: x => x.SuspendedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AccountStates_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AccountSuspensionEvents",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Suspended = table.Column<bool>(type: "bit", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    PreviousRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountSuspensionEvents", x => x.Id);
                    table.CheckConstraint("CK_AccountSuspensionEvents_Reason", "LEN([Reason]) BETWEEN 1 AND 1000");
                    table.ForeignKey(
                        name: "FK_AccountSuspensionEvents_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AccountSuspensionEvents_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdminMfaFactors",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProtectedSecret = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    LastAcceptedStep = table.Column<long>(type: "bigint", nullable: false),
                    RecoveryHashes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminMfaFactors", x => x.UserId);
                    table.CheckConstraint("CK_AdminMfaFactors_RecoveryHashes", "ISJSON([RecoveryHashes]) = 1");
                    table.CheckConstraint("CK_AdminMfaFactors_Step", "[LastAcceptedStep] >= 0");
                    table.ForeignKey(
                        name: "FK_AdminMfaFactors_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdminMfaSessions",
                schema: "identity",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SecurityStamp = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    AuthorizationEpoch = table.Column<long>(type: "bigint", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ChallengeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ChallengeKind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    ChallengeExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PendingProtectedSecret = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    PasswordVerifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ProofIssuedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ProofExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    StepUpAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminMfaSessions", x => x.SessionId);
                    table.CheckConstraint("CK_AdminMfaSessions_Challenge", "([ChallengeId] IS NULL AND [ChallengeKind] IS NULL AND [ChallengeExpiresAt] IS NULL AND [PasswordVerifiedAt] IS NULL AND [PendingProtectedSecret] IS NULL) OR ([ChallengeId] IS NOT NULL AND [ChallengeExpiresAt] IS NOT NULL AND [ChallengeKind] IS NOT NULL AND (([ChallengeKind] = 'Verify' AND [PasswordVerifiedAt] IS NULL AND [PendingProtectedSecret] IS NULL) OR ([ChallengeKind] IN ('Enroll','Rotate') AND [PasswordVerifiedAt] IS NOT NULL AND [PendingProtectedSecret] IS NOT NULL)))");
                    table.CheckConstraint("CK_AdminMfaSessions_Epoch", "[AuthorizationEpoch] >= 0");
                    table.CheckConstraint("CK_AdminMfaSessions_Proof", "([ProofIssuedAt] IS NULL AND [ProofExpiresAt] IS NULL AND [StepUpAt] IS NULL) OR ([ProofIssuedAt] IS NOT NULL AND [ProofExpiresAt] IS NOT NULL AND [StepUpAt] IS NOT NULL AND [ProofExpiresAt] > [ProofIssuedAt] AND [ProofExpiresAt] <= DATEADD(hour,8,[ProofIssuedAt]) AND [StepUpAt] >= [ProofIssuedAt] AND [StepUpAt] < [ProofExpiresAt])");
                    table.CheckConstraint("CK_AdminMfaSessions_Revoked", "[RevokedAt] IS NULL OR ([ChallengeId] IS NULL AND [ProofIssuedAt] IS NULL)");
                    table.ForeignKey(
                        name: "FK_AdminMfaSessions_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdminMfaThrottles",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Failures = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminMfaThrottles", x => x.UserId);
                    table.CheckConstraint("CK_AdminMfaThrottles_Json", "ISJSON([Failures]) = 1");
                    table.ForeignKey(
                        name: "FK_AdminMfaThrottles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AssignmentBatches",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssignmentBatches_AspNetUsers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TargetType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TargetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CorrelationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SafeDetails = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.CheckConstraint("CK_AuditLogs_SafeDetails", "[SafeDetails] IS NULL OR ISJSON([SafeDetails]) = 1");
                    table.ForeignKey(
                        name: "FK_AuditLogs_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GovernedRoleGrants",
                schema: "identity",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PermissionCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    GrantedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GrantedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GovernedRoleGrants", x => new { x.RoleId, x.PermissionCode });
                    table.ForeignKey(
                        name: "FK_GovernedRoleGrants_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GovernedRoleGrants_AspNetUsers_GrantedBy",
                        column: x => x.GrantedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LeaderboardModerationEvents",
                schema: "engagement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Excluded = table.Column<bool>(type: "bit", nullable: false),
                    PreviousEventId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaderboardModerationEvents", x => x.Id);
                    table.UniqueConstraint("AK_LeaderboardModerationEvents_LearnerId_Id", x => new { x.LearnerId, x.Id });
                    table.CheckConstraint("CK_LeaderboardModeration_Predecessor", "([PreviousEventId] IS NULL AND [Excluded]=1) OR ([PreviousEventId] IS NOT NULL AND [PreviousEventId]<>[Id])");
                    table.CheckConstraint("CK_LeaderboardModeration_Reason", "LEN(LTRIM(RTRIM([Reason]))) BETWEEN 1 AND 1000");
                    table.CheckConstraint("CK_LeaderboardModeration_Utc", "DATEPART(TZOFFSET,[OccurredAt])=0");
                    table.ForeignKey(
                        name: "FK_LeaderboardModerationEvents_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LeaderboardModerationEvents_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LeaderboardModerationEvents_LeaderboardModerationEvents_LearnerId_PreviousEventId",
                        columns: x => new { x.LearnerId, x.PreviousEventId },
                        principalSchema: "engagement",
                        principalTable: "LeaderboardModerationEvents",
                        principalColumns: new[] { "LearnerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LearnerAvatars",
                schema: "academic",
                columns: table => new
                {
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearnerAvatars", x => x.LearnerId);
                    table.ForeignKey(
                        name: "FK_LearnerAvatars_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Learners",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Learners", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Learners_AspNetUsers_Id",
                        column: x => x.Id,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LearningProfiles",
                schema: "identity",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Level = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Goal = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Accent = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    DailyMinutes = table.Column<int>(type: "int", nullable: false),
                    TimeZoneId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    LeaderboardDisplayMode = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    LeaderboardDisplayName = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Rev = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningProfiles", x => x.UserId);
                    table.CheckConstraint("CK_LearningProfiles_Accent", "[Accent] IS NULL OR [Accent] IN ('US','UK')");
                    table.CheckConstraint("CK_LearningProfiles_DisplayMode", "[LeaderboardDisplayMode] IN ('ShowName','Anonymous')");
                    table.CheckConstraint("CK_LearningProfiles_Level", "[Level] IN ('A1','A2','B1','B2','C1','C2')");
                    table.CheckConstraint("CK_LearningProfiles_Minutes", "[DailyMinutes] BETWEEN 5 AND 180");
                    table.ForeignKey(
                        name: "FK_LearningProfiles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MediaAssets",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ObjectKey = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ContentHash = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    MimeType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ByteLength = table.Column<long>(type: "bigint", nullable: false),
                    LicenseCode = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    LicenseEvidence = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Attribution = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RightsConfirmedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaAssets", x => x.Id);
                    table.CheckConstraint("CK_MediaAssets_Hash", "LEN([ContentHash]) = 64 AND [ContentHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9a-f]%'");
                    table.CheckConstraint("CK_MediaAssets_Length", "[ByteLength] BETWEEN 1 AND 16777216");
                    table.CheckConstraint("CK_MediaAssets_Rights", "LEN([LicenseCode])>0 AND LEN([LicenseEvidence])>0 AND LEN([Attribution])>0 AND DATEPART(TZOFFSET,[RightsConfirmedAt])=0");
                    table.CheckConstraint("CK_MediaAssets_Status", "[Status] IN ('PendingScan','Ready','Quarantined')");
                    table.ForeignKey(
                        name: "FK_MediaAssets_AspNetUsers_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Sessions",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sessions_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherApplications",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicantLearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FullName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Bio = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    TeachingExperience = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Motivation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    QualificationSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Rev = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DecidedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DecisionReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherApplications", x => x.Id);
                    table.UniqueConstraint("AK_TeacherApplications_Id_ApplicantLearnerId", x => new { x.Id, x.ApplicantLearnerId });
                    table.CheckConstraint("CK_TeacherApplications_Decision", "[DecidedBy] IS NULL OR ([DecidedBy] <> [ApplicantLearnerId] AND [DecidedAt] >= [SubmittedAt])");
                    table.CheckConstraint("CK_TeacherApplications_Lineage", "[PreviousApplicationId] IS NULL OR [PreviousApplicationId] <> [Id]");
                    table.CheckConstraint("CK_TeacherApplications_Status", "([Status] = 'Pending' AND [DecidedBy] IS NULL AND [DecidedAt] IS NULL AND [DecisionReason] IS NULL) OR ([Status] = 'Rejected' AND [DecidedBy] IS NOT NULL AND [DecidedAt] IS NOT NULL AND LEN([DecisionReason]) > 0 AND [DecisionReason] IS NOT NULL) OR ([Status] = 'Approved' AND [DecidedBy] IS NOT NULL AND [DecidedAt] IS NOT NULL AND [DecisionReason] IS NULL)");
                    table.ForeignKey(
                        name: "FK_TeacherApplications_AspNetUsers_ApplicantLearnerId",
                        column: x => x.ApplicantLearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherApplications_AspNetUsers_DecidedBy",
                        column: x => x.DecidedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherApplications_TeacherApplications_PreviousApplicationId_ApplicantLearnerId",
                        columns: x => new { x.PreviousApplicationId, x.ApplicantLearnerId },
                        principalSchema: "identity",
                        principalTable: "TeacherApplications",
                        principalColumns: new[] { "Id", "ApplicantLearnerId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CourseContributors",
                schema: "content",
                columns: table => new
                {
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseContributors", x => new { x.CourseVersionId, x.UserId });
                    table.ForeignKey(
                        name: "FK_CourseContributors_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseContributors_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseContributors_CourseVersions_OriginVersionId",
                        column: x => x.OriginVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CourseReviews",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IntakeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseReviews", x => x.Id);
                    table.UniqueConstraint("AK_CourseReviews_Id_UserId_CourseId", x => new { x.Id, x.UserId, x.CourseId });
                    table.CheckConstraint("CK_CourseReviews_Body", "[Body] IS NULL OR LEN([Body]) BETWEEN 1 AND 2000");
                    table.CheckConstraint("CK_CourseReviews_Rating", "[Rating] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_CourseReviews_Time", "[UpdatedAt]>=[CreatedAt]");
                    table.ForeignKey(
                        name: "FK_CourseReviews_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseReviews_CourseVersions_CourseId_IntakeVersionId",
                        columns: x => new { x.CourseId, x.IntakeVersionId },
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumns: new[] { "CourseId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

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

            migrationBuilder.CreateTable(
                name: "Enrollments",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    EnrolledAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enrollments", x => x.Id);
                    table.UniqueConstraint("AK_Enrollments_Id_CourseVersionId", x => new { x.Id, x.CourseVersionId });
                    table.UniqueConstraint("AK_Enrollments_Id_UserId_CourseVersionId", x => new { x.Id, x.UserId, x.CourseVersionId });
                    table.CheckConstraint("CK_Enrollments_Status", "[Status] IN ('Active', 'Withdrawn', 'Completed')");
                    table.ForeignKey(
                        name: "FK_Enrollments_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Enrollments_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LegacyReviewEvidence",
                schema: "content",
                columns: table => new
                {
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ReviewerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyReviewEvidence", x => x.CourseVersionId);
                    table.ForeignKey(
                        name: "FK_LegacyReviewEvidence_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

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

            migrationBuilder.CreateTable(
                name: "ReportModeratorScopes",
                schema: "governance",
                columns: table => new
                {
                    ModeratorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnchorVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GrantedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GrantedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportModeratorScopes", x => new { x.ModeratorId, x.CourseId });
                    table.ForeignKey(
                        name: "FK_ReportModeratorScopes_AspNetUsers_GrantedBy",
                        column: x => x.GrantedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportModeratorScopes_AspNetUsers_ModeratorId",
                        column: x => x.ModeratorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportModeratorScopes_CourseVersions_CourseId_AnchorVersionId",
                        columns: x => new { x.CourseId, x.AnchorVersionId },
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumns: new[] { "CourseId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReviewRequests",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Round = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    SubmittedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SubmittedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DecidedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedReviewerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AssignmentRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewRequests", x => x.Id);
                    table.CheckConstraint("CK_ReviewRequests_Decision", "([Status] = 'Open' AND [DecidedAt] IS NULL AND [DecidedBy] IS NULL AND [Reason] IS NULL) OR ([Status] = 'Returned' AND [DecidedAt] IS NOT NULL AND [DecidedBy] IS NOT NULL AND [Reason] IS NOT NULL AND LEN([Reason]) > 0) OR ([Status] = 'Approved' AND [DecidedAt] IS NOT NULL AND [DecidedBy] IS NOT NULL AND [Reason] IS NULL)");
                    table.CheckConstraint("CK_ReviewRequests_Round", "[Round] >= 1");
                    table.ForeignKey(
                        name: "FK_ReviewRequests_AspNetUsers_AssignedReviewerId",
                        column: x => x.AssignedReviewerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReviewRequests_AspNetUsers_DecidedBy",
                        column: x => x.DecidedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReviewRequests_AspNetUsers_SubmittedBy",
                        column: x => x.SubmittedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReviewRequests_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Sections",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LogicalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Objective = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Position = table.Column<int>(type: "int", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sections", x => x.Id);
                    table.CheckConstraint("CK_Sections_Position", "[Position] >= 1");
                    table.ForeignKey(
                        name: "FK_Sections_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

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

            migrationBuilder.CreateTable(
                name: "CurriculumChapters",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurriculumVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LogicalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumChapters", x => x.Id);
                    table.UniqueConstraint("AK_CurriculumChapters_CurriculumVersionId_Id", x => new { x.CurriculumVersionId, x.Id });
                    table.CheckConstraint("CK_CurriculumChapters_Position", "[Position] > 0");
                    table.ForeignKey(
                        name: "FK_CurriculumChapters_CurriculumVersions_CurriculumVersionId",
                        column: x => x.CurriculumVersionId,
                        principalSchema: "learning",
                        principalTable: "CurriculumVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LearnerPathSelections",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurriculumVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SelectedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearnerPathSelections", x => x.Id);
                    table.CheckConstraint("CK_LearnerPathSelections_Time", "[EndedAt] IS NULL OR [EndedAt] >= [SelectedAt]");
                    table.ForeignKey(
                        name: "FK_LearnerPathSelections_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LearnerPathSelections_CurriculumVersions_CurriculumVersionId",
                        column: x => x.CurriculumVersionId,
                        principalSchema: "learning",
                        principalTable: "CurriculumVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VersionTopics",
                schema: "content",
                columns: table => new
                {
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TopicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VersionTopics", x => new { x.CourseVersionId, x.TopicId });
                    table.ForeignKey(
                        name: "FK_VersionTopics_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VersionTopics_Topics_TopicId",
                        column: x => x.TopicId,
                        principalSchema: "content",
                        principalTable: "Topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyGroups",
                schema: "retention",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CollectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Level = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    TopicId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyGroups", x => x.Id);
                    table.UniqueConstraint("AK_VocabularyGroups_CollectionId_Id", x => new { x.CollectionId, x.Id });
                    table.CheckConstraint("CK_VocabularyGroups_Level", "[Level] IN ('A1', 'A2', 'B1', 'B2', 'C1', 'C2')");
                    table.CheckConstraint("CK_VocabularyGroups_Position", "[Position] >= 1");
                    table.ForeignKey(
                        name: "FK_VocabularyGroups_Topics_TopicId",
                        column: x => x.TopicId,
                        principalSchema: "content",
                        principalTable: "Topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VocabularyGroups_VocabularyCollections_CollectionId",
                        column: x => x.CollectionId,
                        principalSchema: "retention",
                        principalTable: "VocabularyCollections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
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

            migrationBuilder.CreateTable(
                name: "StudyMaterials",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Module = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    IsArchived = table.Column<bool>(type: "bit", nullable: false),
                    Published = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Draft = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VocabularyEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyMaterials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyMaterials_VocabularyEntries_VocabularyEntryId",
                        column: x => x.VocabularyEntryId,
                        principalSchema: "retention",
                        principalTable: "VocabularyEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherAccountLinks",
                schema: "identity",
                columns: table => new
                {
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerKind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    TeacherKind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherAccountLinks", x => x.LearnerId);
                    table.UniqueConstraint("AK_TeacherAccountLinks_LearnerId_TeacherId", x => new { x.LearnerId, x.TeacherId });
                    table.UniqueConstraint("AK_TeacherAccountLinks_TeacherId", x => x.TeacherId);
                    table.CheckConstraint("CK_TeacherAccountLinks_Kind", "[LearnerId] <> [TeacherId] AND [LearnerKind] = 'Learner' AND [TeacherKind] = 'Teacher'");
                    table.CheckConstraint("CK_TeacherAccountLinks_Utc", "DATEPART(TZOFFSET,[CreatedAt]) = 0");
                    table.ForeignKey(
                        name: "FK_TeacherAccountLinks_AccountStates_LearnerId_LearnerKind",
                        columns: x => new { x.LearnerId, x.LearnerKind },
                        principalSchema: "identity",
                        principalTable: "AccountStates",
                        principalColumns: new[] { "UserId", "AccountKind" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherAccountLinks_AccountStates_TeacherId_TeacherKind",
                        columns: x => new { x.TeacherId, x.TeacherKind },
                        principalSchema: "identity",
                        principalTable: "AccountStates",
                        principalColumns: new[] { "UserId", "AccountKind" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PrivateMediaPayloads",
                schema: "content",
                columns: table => new
                {
                    AssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Bytes = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrivateMediaPayloads", x => x.AssetId);
                    table.CheckConstraint("CK_PrivateMediaPayloads_Length", "DATALENGTH([Bytes]) BETWEEN 1 AND 16777216");
                    table.ForeignKey(
                        name: "FK_PrivateMediaPayloads_MediaAssets_AssetId",
                        column: x => x.AssetId,
                        principalSchema: "content",
                        principalTable: "MediaAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherQuestions",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Prompt = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Level = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Skill = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Topic = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    OptionsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CorrectIndex = table.Column<int>(type: "int", nullable: false),
                    Explanation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Passage = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    AudioAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ArchivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherQuestions", x => x.Id);
                    table.CheckConstraint("CK_TeacherQuestions_CorrectIndex", "[CorrectIndex] BETWEEN 0 AND 7");
                    table.ForeignKey(
                        name: "FK_TeacherQuestions_AspNetUsers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherQuestions_MediaAssets_AudioAssetId",
                        column: x => x.AudioAssetId,
                        principalSchema: "content",
                        principalTable: "MediaAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherDecisionReceipts",
                schema: "identity",
                columns: table => new
                {
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpectedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherDecisionReceipts", x => x.ApplicationId);
                    table.CheckConstraint("CK_TeacherDecisionReceipts_Revision", "[ExpectedRevision] <> [Revision]");
                    table.ForeignKey(
                        name: "FK_TeacherDecisionReceipts_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherDecisionReceipts_AspNetUsers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherDecisionReceipts_TeacherApplications_ApplicationId",
                        column: x => x.ApplicationId,
                        principalSchema: "identity",
                        principalTable: "TeacherApplications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherPartnershipNotices",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherPartnershipNotices", x => x.Id);
                    table.CheckConstraint("CK_TeacherPartnershipNotices_Kind", "[Kind] IN ('Rejected','Approved','Reissued','Activated')");
                    table.ForeignKey(
                        name: "FK_TeacherPartnershipNotices_TeacherApplications_ApplicationId_LearnerId",
                        columns: x => new { x.ApplicationId, x.LearnerId },
                        principalSchema: "identity",
                        principalTable: "TeacherApplications",
                        principalColumns: new[] { "Id", "ApplicantLearnerId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CourseReviewReceipts",
                schema: "governance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayloadHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseReviewReceipts", x => new { x.UserId, x.RequestKey });
                    table.ForeignKey(
                        name: "FK_CourseReviewReceipts_CourseReviews_ReviewId_UserId_CourseId",
                        columns: x => new { x.ReviewId, x.UserId, x.CourseId },
                        principalSchema: "governance",
                        principalTable: "CourseReviews",
                        principalColumns: new[] { "Id", "UserId", "CourseId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReviewSubmissionAudits",
                schema: "content",
                columns: table => new
                {
                    ReviewRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewSubmissionAudits", x => x.ReviewRequestId);
                    table.ForeignKey(
                        name: "FK_ReviewSubmissionAudits_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReviewSubmissionAudits_ReviewRequests_ReviewRequestId",
                        column: x => x.ReviewRequestId,
                        principalSchema: "content",
                        principalTable: "ReviewRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Lessons",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LogicalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    PassThresholdOverride = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lessons", x => x.Id);
                    table.UniqueConstraint("AK_Lessons_CourseVersionId_Id", x => new { x.CourseVersionId, x.Id });
                    table.CheckConstraint("CK_Lessons_Position", "[Position] >= 1");
                    table.CheckConstraint("CK_Lessons_Threshold", "[PassThresholdOverride] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_Lessons_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Lessons_Sections_SectionId",
                        column: x => x.SectionId,
                        principalSchema: "content",
                        principalTable: "Sections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VocabularyGroupEntries",
                schema: "retention",
                columns: table => new
                {
                    GroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VocabularyGroupEntries", x => new { x.GroupId, x.EntryId });
                    table.CheckConstraint("CK_VocabularyGroupEntries_Position", "[Position] >= 1");
                    table.ForeignKey(
                        name: "FK_VocabularyGroupEntries_VocabularyEntries_EntryId",
                        column: x => x.EntryId,
                        principalSchema: "retention",
                        principalTable: "VocabularyEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VocabularyGroupEntries_VocabularyGroups_GroupId",
                        column: x => x.GroupId,
                        principalSchema: "retention",
                        principalTable: "VocabularyGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReviewLogs",
                schema: "retention",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerVocabularyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    PayloadHash = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    Rating = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false, collation: "Latin1_General_100_BIN2"),
                    WasDue = table.Column<bool>(type: "bit", nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    PreviousStage = table.Column<int>(type: "int", nullable: false),
                    PreviousDueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    NextStage = table.Column<int>(type: "int", nullable: false),
                    NextDueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewLogs", x => x.Id);
                    table.CheckConstraint("CK_ReviewLogs_Due", "[NextDueAt] >= [ReviewedAt] AND (([WasDue] = 1 AND [PreviousDueAt] <= [ReviewedAt]) OR ([WasDue] = 0 AND [PreviousDueAt] > [ReviewedAt]))");
                    table.CheckConstraint("CK_ReviewLogs_Rating", "[Rating] IN ('Again','Hard','Good','Easy')");
                    table.CheckConstraint("CK_ReviewLogs_Stages", "[PreviousStage] BETWEEN 0 AND 6 AND [NextStage] BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_ReviewLogs_Utc", "DATEPART(TZOFFSET, [PreviousDueAt]) = 0 AND DATEPART(TZOFFSET, [NextDueAt]) = 0 AND DATEPART(TZOFFSET, [ReviewedAt]) = 0");
                    table.ForeignKey(
                        name: "FK_ReviewLogs_LearnerVocabulary_LearnerVocabularyId",
                        column: x => x.LearnerVocabularyId,
                        principalSchema: "retention",
                        principalTable: "LearnerVocabulary",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherActivationGrants",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IssuedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IssuedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ConsumedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ConsumedRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherActivationGrants", x => x.Id);
                    table.CheckConstraint("CK_TeacherActivationGrants_Expiry", "[ExpiresAt] = DATEADD(hour,72,[IssuedAt])");
                    table.CheckConstraint("CK_TeacherActivationGrants_Terminal", "(([ConsumedAt] IS NULL AND [ConsumedRequestId] IS NULL) OR ([ConsumedAt] IS NOT NULL AND [ConsumedRequestId] IS NOT NULL AND [ConsumedAt] >= [IssuedAt] AND [ConsumedAt] < [ExpiresAt] AND [RevokedAt] IS NULL)) AND ([RevokedAt] IS NULL OR [RevokedAt] >= [IssuedAt])");
                    table.ForeignKey(
                        name: "FK_TeacherActivationGrants_AspNetUsers_IssuedBy",
                        column: x => x.IssuedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherActivationGrants_TeacherAccountLinks_LearnerId_TeacherId",
                        columns: x => new { x.LearnerId, x.TeacherId },
                        principalSchema: "identity",
                        principalTable: "TeacherAccountLinks",
                        principalColumns: new[] { "LearnerId", "TeacherId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherCourseScopes",
                schema: "content",
                columns: table => new
                {
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnchorVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChangedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Authoring = table.Column<bool>(type: "bit", nullable: false),
                    Guidance = table.Column<bool>(type: "bit", nullable: false),
                    Analytics = table.Column<bool>(type: "bit", nullable: false),
                    ChangedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherCourseScopes", x => new { x.TeacherId, x.CourseId });
                    table.ForeignKey(
                        name: "FK_TeacherCourseScopes_AspNetUsers_ChangedBy",
                        column: x => x.ChangedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherCourseScopes_CourseVersions_CourseId_AnchorVersionId",
                        columns: x => new { x.CourseId, x.AnchorVersionId },
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumns: new[] { "CourseId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherCourseScopes_TeacherAccountLinks_TeacherId",
                        column: x => x.TeacherId,
                        principalSchema: "identity",
                        principalTable: "TeacherAccountLinks",
                        principalColumn: "TeacherId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherOfferings",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: true),
                    IsOpen = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherOfferings", x => x.Id);
                    table.UniqueConstraint("AK_TeacherOfferings_Id_TeacherId", x => new { x.Id, x.TeacherId });
                    table.CheckConstraint("CK_TeacherOfferings_Capacity", "[Capacity] IS NULL OR [Capacity]>0");
                    table.ForeignKey(
                        name: "FK_TeacherOfferings_TeacherAccountLinks_TeacherId",
                        column: x => x.TeacherId,
                        principalSchema: "identity",
                        principalTable: "TeacherAccountLinks",
                        principalColumn: "TeacherId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Assignments",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Instructions = table.Column<string>(type: "nvarchar(1200)", maxLength: 1200, nullable: false),
                    ActivityId = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PassPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Feedback = table.Column<string>(type: "nvarchar(1200)", maxLength: 1200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assignments", x => x.Id);
                    table.CheckConstraint("CK_AcademicAssignments_PassPercent", "[PassPercent] > 0 AND [PassPercent] <= 100");
                    table.ForeignKey(
                        name: "FK_Assignments_AspNetUsers_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_AssignmentBatches_BatchId",
                        column: x => x.BatchId,
                        principalSchema: "academic",
                        principalTable: "AssignmentBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignments_Lessons_LessonId",
                        column: x => x.LessonId,
                        principalSchema: "content",
                        principalTable: "Lessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ContentBlocks",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SchemaVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RequiresAcknowledgment = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentBlocks", x => x.Id);
                    table.CheckConstraint("CK_ContentBlocks_Acknowledgment", "[RequiresAcknowledgment] = 0 OR [Type] = 'Instruction'");
                    table.CheckConstraint("CK_ContentBlocks_Position", "[Position] >= 1");
                    table.ForeignKey(
                        name: "FK_ContentBlocks_Lessons_LessonId",
                        column: x => x.LessonId,
                        principalSchema: "content",
                        principalTable: "Lessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CurriculumItems",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurriculumVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChapterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LogicalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VocabularyCollectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VocabularyGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumItems", x => x.Id);
                    table.CheckConstraint("CK_CurriculumItems_Position", "[Position] > 0");
                    table.CheckConstraint("CK_CurriculumItems_Resource", "([Kind] IN ('SentenceLesson', 'GrammarLesson') AND [CourseVersionId] IS NOT NULL AND [LessonId] IS NOT NULL\n AND [VocabularyCollectionId] IS NULL AND [VocabularyGroupId] IS NULL)\nOR ([Kind] = 'VocabularyGroup' AND [CourseVersionId] IS NULL AND [LessonId] IS NULL\n AND [VocabularyCollectionId] IS NOT NULL AND [VocabularyGroupId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_CurriculumItems_CurriculumChapters_CurriculumVersionId_ChapterId",
                        columns: x => new { x.CurriculumVersionId, x.ChapterId },
                        principalSchema: "learning",
                        principalTable: "CurriculumChapters",
                        principalColumns: new[] { "CurriculumVersionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CurriculumItems_Lessons_CourseVersionId_LessonId",
                        columns: x => new { x.CourseVersionId, x.LessonId },
                        principalSchema: "content",
                        principalTable: "Lessons",
                        principalColumns: new[] { "CourseVersionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CurriculumItems_VocabularyGroups_VocabularyCollectionId_VocabularyGroupId",
                        columns: x => new { x.VocabularyCollectionId, x.VocabularyGroupId },
                        principalSchema: "retention",
                        principalTable: "VocabularyGroups",
                        principalColumns: new[] { "CollectionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DiscussionComments",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorKind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Text = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EditedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RemovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscussionComments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DiscussionComments_AspNetUsers_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DiscussionComments_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DiscussionComments_DiscussionComments_ParentId",
                        column: x => x.ParentId,
                        principalSchema: "academic",
                        principalTable: "DiscussionComments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DiscussionComments_Lessons_LessonId",
                        column: x => x.LessonId,
                        principalSchema: "content",
                        principalTable: "Lessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Sessions",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SnapshotVersion = table.Column<int>(type: "int", nullable: true),
                    IdleTimeoutSeconds = table.Column<int>(type: "int", nullable: true),
                    AttemptSelection = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Mode = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Cursor = table.Column<int>(type: "int", nullable: false),
                    EffectivePassThreshold = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    ThresholdSource = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ScorePolicyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LessonTitle = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    LessonInstruction = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    StartRequestKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    StartPayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastActivityAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PausedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Id);
                    table.UniqueConstraint("AK_Sessions_Id_CourseVersionId_LessonId", x => new { x.Id, x.CourseVersionId, x.LessonId });
                    table.UniqueConstraint("AK_Sessions_Id_EnrollmentId_LessonId", x => new { x.Id, x.EnrollmentId, x.LessonId });
                    table.CheckConstraint("CK_Sessions_Cursor", "[Cursor] >= 0");
                    table.CheckConstraint("CK_Sessions_Status", "[Status] IN ('Active', 'Paused', 'Completed', 'Abandoned')");
                    table.CheckConstraint("CK_Sessions_Threshold", "[EffectivePassThreshold] >= 0 AND [EffectivePassThreshold] <= 100");
                    table.CheckConstraint("CK_Sessions_ThresholdSource", "[ThresholdSource] IN ('Global', 'Course', 'Lesson')");
                    table.ForeignKey(
                        name: "FK_Sessions_Enrollments_EnrollmentId_CourseVersionId",
                        columns: x => new { x.EnrollmentId, x.CourseVersionId },
                        principalSchema: "learning",
                        principalTable: "Enrollments",
                        principalColumns: new[] { "Id", "CourseVersionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sessions_Lessons_CourseVersionId_LessonId",
                        columns: x => new { x.CourseVersionId, x.LessonId },
                        principalSchema: "content",
                        principalTable: "Lessons",
                        principalColumns: new[] { "CourseVersionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Sessions_PolicyVersions_ScorePolicyId",
                        column: x => x.ScorePolicyId,
                        principalSchema: "ops",
                        principalTable: "PolicyVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LearningRelationships",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OfferingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OfferingRevisionAtJoin = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JoinRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransferFromRelationshipId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TransferFromRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Alias = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TeacherDisplayName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    SharingPolicyVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ConsentedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ActivatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    TeacherEpochAtActivation = table.Column<long>(type: "bigint", nullable: false),
                    LearnerEpochAtActivation = table.Column<long>(type: "bigint", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    EndKind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LearningRelationships", x => x.Id);
                    table.UniqueConstraint("AK_LearningRelationships_Id_CourseVersionId", x => new { x.Id, x.CourseVersionId });
                    table.UniqueConstraint("AK_LearningRelationships_Id_EnrollmentId", x => new { x.Id, x.EnrollmentId });
                    table.UniqueConstraint("AK_LearningRelationships_Id_EnrollmentId_CourseVersionId", x => new { x.Id, x.EnrollmentId, x.CourseVersionId });
                    table.CheckConstraint("CK_LearningRelationships_Consent", "[TeacherId]<>[LearnerId] AND [SharingPolicyVersion]='guided/1' AND [ConsentedAt]=[ActivatedAt] AND [TeacherEpochAtActivation]>=0 AND [LearnerEpochAtActivation]>=0 AND LEN([Alias]) BETWEEN 1 AND 80");
                    table.CheckConstraint("CK_LearningRelationships_End", "([EndedAt] IS NULL AND [EndedBy] IS NULL AND [EndReason] IS NULL AND [EndKind] IS NULL) OR ([EndedAt]>=[ActivatedAt] AND (([EndKind]='Revoked' AND [EndedBy] IS NULL AND [EndReason] IS NOT NULL) OR ([EndKind]='LearnerEnded' AND [EndedBy]=[LearnerId]) OR ([EndKind]='TeacherEnded' AND [EndedBy]=[TeacherId] AND [EndReason] IS NOT NULL)))");
                    table.CheckConstraint("CK_LearningRelationships_Transfer", "([TransferFromRelationshipId] IS NULL AND [TransferFromRevision] IS NULL) OR ([TransferFromRelationshipId] IS NOT NULL AND [TransferFromRevision] IS NOT NULL AND [TransferFromRelationshipId]<>[Id])");
                    table.ForeignKey(
                        name: "FK_LearningRelationships_AspNetUsers_EndedBy",
                        column: x => x.EndedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LearningRelationships_CourseVersions_CourseVersionId",
                        column: x => x.CourseVersionId,
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LearningRelationships_Enrollments_EnrollmentId_LearnerId_CourseVersionId",
                        columns: x => new { x.EnrollmentId, x.LearnerId, x.CourseVersionId },
                        principalSchema: "learning",
                        principalTable: "Enrollments",
                        principalColumns: new[] { "Id", "UserId", "CourseVersionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LearningRelationships_LearningRelationships_TransferFromRelationshipId_EnrollmentId",
                        columns: x => new { x.TransferFromRelationshipId, x.EnrollmentId },
                        principalSchema: "learning",
                        principalTable: "LearningRelationships",
                        principalColumns: new[] { "Id", "EnrollmentId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LearningRelationships_TeacherOfferings_OfferingId_TeacherId",
                        columns: x => new { x.OfferingId, x.TeacherId },
                        principalSchema: "learning",
                        principalTable: "TeacherOfferings",
                        principalColumns: new[] { "Id", "TeacherId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Exercises",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EvaluatorVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    AnswerJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Feedback = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Hint = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Required = table.Column<bool>(type: "bit", nullable: false),
                    MaxPoints = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Exercises", x => x.Id);
                    table.CheckConstraint("CK_Exercises_MaxPoints", "[MaxPoints] BETWEEN 1 AND 100");
                    table.ForeignKey(
                        name: "FK_Exercises_ContentBlocks_BlockId",
                        column: x => x.BlockId,
                        principalSchema: "content",
                        principalTable: "ContentBlocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VideoAttachments",
                schema: "content",
                columns: table => new
                {
                    BlockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CaptionsAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TranscriptAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoAttachments", x => x.BlockId);
                    table.CheckConstraint("CK_VideoAttachments_Distinct", "[VideoAssetId] <> [CaptionsAssetId] AND [VideoAssetId] <> [TranscriptAssetId] AND [CaptionsAssetId] <> [TranscriptAssetId]");
                    table.ForeignKey(
                        name: "FK_VideoAttachments_ContentBlocks_BlockId",
                        column: x => x.BlockId,
                        principalSchema: "content",
                        principalTable: "ContentBlocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VideoAttachments_MediaAssets_CaptionsAssetId",
                        column: x => x.CaptionsAssetId,
                        principalSchema: "content",
                        principalTable: "MediaAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VideoAttachments_MediaAssets_TranscriptAssetId",
                        column: x => x.TranscriptAssetId,
                        principalSchema: "content",
                        principalTable: "MediaAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VideoAttachments_MediaAssets_VideoAssetId",
                        column: x => x.VideoAssetId,
                        principalSchema: "content",
                        principalTable: "MediaAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DiscussionReports",
                schema: "academic",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReporterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ModeratorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InvestigationAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    InvestigationNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    HiddenOnResolution = table.Column<bool>(type: "bit", nullable: true),
                    Resolution = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscussionReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DiscussionReports_AspNetUsers_ModeratorId",
                        column: x => x.ModeratorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DiscussionReports_AspNetUsers_ReporterId",
                        column: x => x.ReporterId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DiscussionReports_DiscussionComments_CommentId",
                        column: x => x.CommentId,
                        principalSchema: "academic",
                        principalTable: "DiscussionComments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SessionActivities",
                schema: "learning",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExerciseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Position = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SchemaVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    EvaluatorVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    AnswerJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Feedback = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Hint = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Required = table.Column<bool>(type: "bit", nullable: false),
                    RequiresAcknowledgment = table.Column<bool>(type: "bit", nullable: false),
                    MaxPoints = table.Column<int>(type: "int", nullable: false),
                    AcknowledgedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AcknowledgmentKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true, collation: "Latin1_General_100_BIN2"),
                    AcknowledgmentExpectedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionActivities", x => new { x.SessionId, x.BlockId });
                    table.CheckConstraint("CK_SessionActivities_Acknowledgment", "([RequiresAcknowledgment] = 0 OR [Type] = 'Instruction') AND (([AcknowledgedAt] IS NULL AND [AcknowledgmentKey] IS NULL AND [AcknowledgmentExpectedRevision] IS NULL) OR ([RequiresAcknowledgment] = 1 AND [AcknowledgedAt] IS NOT NULL AND [AcknowledgmentKey] IS NOT NULL AND [AcknowledgmentExpectedRevision] IS NOT NULL))");
                    table.CheckConstraint("CK_SessionActivities_Exercise", "([Type] = 'Instruction' AND [ExerciseId] IS NULL AND [EvaluatorVersion] IS NULL AND [AnswerJson] IS NULL AND [Feedback] IS NULL AND [Required] = 0 AND [MaxPoints] = 0) OR ([Type] = 'Exercise' AND [ExerciseId] IS NOT NULL AND [EvaluatorVersion] IS NOT NULL AND [AnswerJson] IS NOT NULL AND [MaxPoints] BETWEEN 1 AND 100)");
                    table.CheckConstraint("CK_SessionActivities_Hint", "[Hint] IS NULL OR [Type] = 'Exercise'");
                    table.CheckConstraint("CK_SessionActivities_Position", "[Position] >= 1");
                    table.CheckConstraint("CK_SessionActivities_Type", "[Type] IN ('Instruction', 'Exercise')");
                    table.ForeignKey(
                        name: "FK_SessionActivities_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SessionCompletions",
                schema: "learning",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExpectedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EarnedPoints = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    MaxPoints = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    ScorePercent = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Passed = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionCompletions", x => x.SessionId);
                    table.CheckConstraint("CK_SessionCompletions_Score", "[EarnedPoints] BETWEEN 0 AND [MaxPoints] AND (([MaxPoints] = 0 AND [ScorePercent] IS NULL AND [Passed] IS NULL) OR ([MaxPoints] > 0 AND [ScorePercent] IS NOT NULL AND [ScorePercent] BETWEEN 0 AND 100))");
                    table.ForeignKey(
                        name: "FK_SessionCompletions_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SessionStartRequests",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionStartRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SessionStartRequests_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalSchema: "learning",
                        principalTable: "Enrollments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessionStartRequests_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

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

            migrationBuilder.CreateTable(
                name: "Reports",
                schema: "governance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReporterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TargetVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelationshipId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Kind = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RequestKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayloadHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    AssigneeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DecisionReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    InvestigatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reports", x => x.Id);
                    table.CheckConstraint("CK_Reports_Reason", "LEN([Reason]) BETWEEN 1 AND 2000");
                    table.CheckConstraint("CK_Reports_State", "([Stage]='Open' AND [AssigneeId] IS NULL AND [InvestigatedAt] IS NULL AND [ResolvedAt] IS NULL AND [DecisionReason] IS NULL AND [Outcome] IS NULL) OR ([Stage]='Assigned' AND [AssigneeId] IS NOT NULL AND [ResolvedAt] IS NULL AND [DecisionReason] IS NULL AND [Outcome] IS NULL) OR ([Stage] IN ('Resolved','Dismissed') AND [AssigneeId] IS NOT NULL AND [ResolvedAt] IS NOT NULL AND [ResolvedAt]>=[CreatedAt] AND [DecisionReason] IS NOT NULL AND [Outcome] IS NOT NULL AND LEN([DecisionReason]) BETWEEN 1 AND 2000 AND LEN([Outcome]) BETWEEN 1 AND 2000)");
                    table.CheckConstraint("CK_Reports_Target", "([Kind]='Course' AND [RelationshipId] IS NULL) OR ([Kind]='GuidedRelationship' AND [RelationshipId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Reports_AspNetUsers_AssigneeId",
                        column: x => x.AssigneeId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reports_AspNetUsers_ReporterId",
                        column: x => x.ReporterId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reports_CourseVersions_CourseId_TargetVersionId",
                        columns: x => new { x.CourseId, x.TargetVersionId },
                        principalSchema: "content",
                        principalTable: "CourseVersions",
                        principalColumns: new[] { "CourseId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reports_LearningRelationships_RelationshipId_TargetVersionId",
                        columns: x => new { x.RelationshipId, x.TargetVersionId },
                        principalSchema: "learning",
                        principalTable: "LearningRelationships",
                        principalColumns: new[] { "Id", "CourseVersionId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherAssignments",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelationshipId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelationshipRevisionAtAssignment = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousAssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Instructions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RequirePass = table.Column<bool>(type: "bit", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Feedback = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FeedbackAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherAssignments", x => x.Id);
                    table.UniqueConstraint("AK_TeacherAssignments_Id_RelationshipId_LessonId", x => new { x.Id, x.RelationshipId, x.LessonId });
                    table.CheckConstraint("CK_TeacherAssignments_Cancel", "([CancelledAt] IS NULL AND [CancelReason] IS NULL) OR ([CancelledAt] IS NOT NULL AND [CancelledAt]>=[AssignedAt])");
                    table.CheckConstraint("CK_TeacherAssignments_Feedback", "([Feedback] IS NULL AND [FeedbackAt] IS NULL) OR ([Feedback] IS NOT NULL AND LEN([Feedback]) BETWEEN 1 AND 1000 AND [FeedbackAt] IS NOT NULL AND [FeedbackAt]>=[AssignedAt] AND [CancelledAt] IS NULL)");
                    table.CheckConstraint("CK_TeacherAssignments_Instruction", "LEN([Instructions]) BETWEEN 1 AND 2000");
                    table.CheckConstraint("CK_TeacherAssignments_Previous", "[PreviousAssignmentId] IS NULL OR [PreviousAssignmentId]<>[Id]");
                    table.ForeignKey(
                        name: "FK_TeacherAssignments_LearningRelationships_RelationshipId_EnrollmentId_CourseVersionId",
                        columns: x => new { x.RelationshipId, x.EnrollmentId, x.CourseVersionId },
                        principalSchema: "learning",
                        principalTable: "LearningRelationships",
                        principalColumns: new[] { "Id", "EnrollmentId", "CourseVersionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherAssignments_Lessons_CourseVersionId_LessonId",
                        columns: x => new { x.CourseVersionId, x.LessonId },
                        principalSchema: "content",
                        principalTable: "Lessons",
                        principalColumns: new[] { "CourseVersionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherAssignments_TeacherAssignments_PreviousAssignmentId_RelationshipId_LessonId",
                        columns: x => new { x.PreviousAssignmentId, x.RelationshipId, x.LessonId },
                        principalSchema: "learning",
                        principalTable: "TeacherAssignments",
                        principalColumns: new[] { "Id", "RelationshipId", "LessonId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AnswerSubmissions",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExerciseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    ResponseJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EvaluatorVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    HintUsed = table.Column<bool>(type: "bit", nullable: false),
                    Revealed = table.Column<bool>(type: "bit", nullable: false),
                    EarnedPoints = table.Column<int>(type: "int", nullable: false),
                    MaxPoints = table.Column<int>(type: "int", nullable: false),
                    Feedback = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ResultRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnswerSubmissions", x => x.Id);
                    table.CheckConstraint("CK_AnswerSubmissions_Attempt", "[AttemptNumber] >= 1");
                    table.CheckConstraint("CK_AnswerSubmissions_Points", "[MaxPoints] BETWEEN 1 AND 100 AND (([IsCorrect] = 1 AND [Revealed] = 0 AND [EarnedPoints] = [MaxPoints]) OR (([IsCorrect] = 0 OR [Revealed] = 1) AND [EarnedPoints] = 0) OR ([EvaluatorVersion] = 'quiz/1' AND [IsCorrect] = 0 AND [Revealed] = 0 AND [EarnedPoints] > 0 AND [EarnedPoints] < [MaxPoints]))");
                    table.ForeignKey(
                        name: "FK_AnswerSubmissions_SessionActivities_SessionId_BlockId",
                        columns: x => new { x.SessionId, x.BlockId },
                        principalSchema: "learning",
                        principalTable: "SessionActivities",
                        principalColumns: new[] { "SessionId", "BlockId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AnswerSubmissions_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SessionAssistance",
                schema: "learning",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExerciseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    BlockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ExpectedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResultRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionAssistance", x => new { x.SessionId, x.ExerciseId, x.Kind });
                    table.CheckConstraint("CK_SessionAssistance_Kind", "[Kind] IN ('Hint', 'Reveal')");
                    table.ForeignKey(
                        name: "FK_SessionAssistance_SessionActivities_SessionId_BlockId",
                        columns: x => new { x.SessionId, x.BlockId },
                        principalSchema: "learning",
                        principalTable: "SessionActivities",
                        principalColumns: new[] { "SessionId", "BlockId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SessionAssistance_Sessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudyDays",
                schema: "engagement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    TimeZoneId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    GoalMinutes = table.Column<int>(type: "int", nullable: false),
                    StartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ActiveTicks = table.Column<long>(type: "bigint", nullable: false),
                    GoalReachedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CheckedInAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    QualifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    QualifyingSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    QualifyingReviewLogId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyDays", x => x.Id);
                    table.UniqueConstraint("AK_StudyDays_LearnerId_Id", x => new { x.LearnerId, x.Id });
                    table.CheckConstraint("CK_StudyDays_CheckIn", "[CheckedInAt] IS NULL OR ([CheckedInAt] >= [StartUtc] AND [CheckedInAt] < [EndUtc] AND DATEPART(TZOFFSET, [CheckedInAt]) = 0)");
                    table.CheckConstraint("CK_StudyDays_Goal", "[GoalMinutes] BETWEEN 5 AND 180 AND [ActiveTicks] >= 0 AND\n(([GoalReachedAt] IS NULL AND [ActiveTicks] < CAST([GoalMinutes] AS bigint) * 600000000) OR\n([GoalReachedAt] IS NOT NULL AND DATEPART(TZOFFSET, [GoalReachedAt]) = 0\n    AND [ActiveTicks] >= CAST([GoalMinutes] AS bigint) * 600000000))");
                    table.CheckConstraint("CK_StudyDays_Qualification", "([QualifiedAt] IS NULL AND [QualifyingSessionId] IS NULL AND [QualifyingReviewLogId] IS NULL)\nOR ([QualifiedAt] IS NOT NULL AND [QualifiedAt] >= [StartUtc] AND [QualifiedAt] < [EndUtc]\n    AND DATEPART(TZOFFSET, [QualifiedAt]) = 0 AND\n    (([QualifyingSessionId] IS NULL AND [QualifyingReviewLogId] IS NOT NULL) OR\n    ([QualifyingSessionId] IS NOT NULL AND [QualifyingReviewLogId] IS NULL)))");
                    table.CheckConstraint("CK_StudyDays_Window", "[StartUtc] < [EndUtc] AND DATEPART(TZOFFSET, [StartUtc]) = 0 AND DATEPART(TZOFFSET, [EndUtc]) = 0");
                    table.ForeignKey(
                        name: "FK_StudyDays_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudyDays_ReviewLogs_QualifyingReviewLogId",
                        column: x => x.QualifyingReviewLogId,
                        principalSchema: "retention",
                        principalTable: "ReviewLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudyDays_SessionCompletions_QualifyingSessionId",
                        column: x => x.QualifyingSessionId,
                        principalSchema: "learning",
                        principalTable: "SessionCompletions",
                        principalColumn: "SessionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReportMutationReceipts",
                schema: "governance",
                columns: table => new
                {
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayloadHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportMutationReceipts", x => new { x.ActorId, x.RequestKey });
                    table.ForeignKey(
                        name: "FK_ReportMutationReceipts_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportMutationReceipts_Reports_ReportId",
                        column: x => x.ReportId,
                        principalSchema: "governance",
                        principalTable: "Reports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DailyPlans",
                schema: "engagement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyDayId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    TimeZoneId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    GoalMinutes = table.Column<int>(type: "int", nullable: false),
                    StartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PlannerVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DurationVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StateJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyPlans", x => x.Id);
                    table.UniqueConstraint("AK_DailyPlans_Id_LearnerId", x => new { x.Id, x.LearnerId });
                    table.CheckConstraint("CK_DailyPlans_Goal", "[GoalMinutes] BETWEEN 5 AND 180");
                    table.CheckConstraint("CK_DailyPlans_State", "ISJSON([StateJson]) = 1");
                    table.CheckConstraint("CK_DailyPlans_Window", "[StartUtc] < [EndUtc] AND DATEPART(TZOFFSET,[StartUtc])=0 AND DATEPART(TZOFFSET,[EndUtc])=0");
                    table.ForeignKey(
                        name: "FK_DailyPlans_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DailyPlans_StudyDays_StudyDayId",
                        column: x => x.StudyDayId,
                        principalSchema: "engagement",
                        principalTable: "StudyDays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudyDayIntervals",
                schema: "engagement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyDayId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyDayIntervals", x => x.Id);
                    table.CheckConstraint("CK_StudyDayIntervals_Range", "[StartUtc] < [EndUtc] AND DATEPART(TZOFFSET, [StartUtc]) = 0 AND DATEPART(TZOFFSET, [EndUtc]) = 0");
                    table.ForeignKey(
                        name: "FK_StudyDayIntervals_StudyDays_StudyDayId",
                        column: x => x.StudyDayId,
                        principalSchema: "engagement",
                        principalTable: "StudyDays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "XpLedger",
                schema: "engagement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Kind = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Delta = table.Column<int>(type: "int", nullable: false),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AcademicSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReviewLogId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StudyDayId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    OriginalGrantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OriginalGrantDelta = table.Column<int>(type: "int", nullable: true),
                    ModeratedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModerationRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ModerationReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_XpLedger", x => x.Id);
                    table.UniqueConstraint("AK_XpLedger_Id_LearnerId_Delta_OccurredAt", x => new { x.Id, x.LearnerId, x.Delta, x.OccurredAt });
                    table.CheckConstraint("CK_XpLedger_Source", "(\n    (([Kind] = 'LessonCompleted' AND [Delta] = 20 OR [Kind] = 'LessonPerfect' AND [Delta] = 10\n        OR [Kind] = 'SectionCompleted' AND [Delta] = 50)\n        AND [SessionId] IS NOT NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NULL)\n    OR ([Kind] = 'DueReview' AND [Delta] = 2 AND [SessionId] IS NULL AND [ReviewLogId] IS NOT NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NULL)\n    OR (([Kind] = 'SelfStudyCompleted' AND [Delta] = 20 OR [Kind] = 'SelfStudyReview' AND [Delta] = 2)\n        AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NOT NULL)\n    OR ([Kind] = 'DailyGoal' AND [Delta] = 15 AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NOT NULL AND [AcademicSessionId] IS NULL)\n)\nAND [OriginalGrantId] IS NULL AND [OriginalGrantDelta] IS NULL AND [ModeratedBy] IS NULL\nAND [ModerationRequestId] IS NULL AND [ModerationReason] IS NULL AND [RecordedAt] IS NULL\nOR ([Kind] = 'Reversal' AND [OriginalGrantId] IS NOT NULL AND [OriginalGrantId] <> [Id]\n    AND [OriginalGrantDelta] IS NOT NULL AND [OriginalGrantDelta] > 0 AND [Delta] = -[OriginalGrantDelta]\n    AND [ModeratedBy] IS NOT NULL AND [ModerationRequestId] IS NOT NULL\n    AND [ModerationReason] IS NOT NULL AND LEN(LTRIM(RTRIM([ModerationReason]))) BETWEEN 1 AND 1000\n    AND [RecordedAt] IS NOT NULL AND [RecordedAt] >= [OccurredAt] AND DATEPART(TZOFFSET,[RecordedAt]) = 0\n    AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NULL)");
                    table.CheckConstraint("CK_XpLedger_Utc", "DATEPART(TZOFFSET, [OccurredAt]) = 0");
                    table.ForeignKey(
                        name: "FK_XpLedger_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_XpLedger_AspNetUsers_ModeratedBy",
                        column: x => x.ModeratedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_XpLedger_ReviewLogs_ReviewLogId",
                        column: x => x.ReviewLogId,
                        principalSchema: "retention",
                        principalTable: "ReviewLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_XpLedger_SessionCompletions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "learning",
                        principalTable: "SessionCompletions",
                        principalColumn: "SessionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_XpLedger_Sessions_AcademicSessionId",
                        column: x => x.AcademicSessionId,
                        principalSchema: "academic",
                        principalTable: "Sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_XpLedger_StudyDays_LearnerId_StudyDayId",
                        columns: x => new { x.LearnerId, x.StudyDayId },
                        principalSchema: "engagement",
                        principalTable: "StudyDays",
                        principalColumns: new[] { "LearnerId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_XpLedger_XpLedger_OriginalGrantId_LearnerId_OriginalGrantDelta_OccurredAt",
                        columns: x => new { x.OriginalGrantId, x.LearnerId, x.OriginalGrantDelta, x.OccurredAt },
                        principalSchema: "engagement",
                        principalTable: "XpLedger",
                        principalColumns: new[] { "Id", "LearnerId", "Delta", "OccurredAt" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DailyPlanReceipts",
                schema: "engagement",
                columns: table => new
                {
                    LearnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    ExpectedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyPlanReceipts", x => new { x.LearnerId, x.RequestId });
                    table.ForeignKey(
                        name: "FK_DailyPlanReceipts_DailyPlans_PlanId_LearnerId",
                        columns: x => new { x.PlanId, x.LearnerId },
                        principalSchema: "engagement",
                        principalTable: "DailyPlans",
                        principalColumns: new[] { "Id", "LearnerId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherProfileSnapshots",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedRevision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Introduction = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Specialties = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Experience = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Qualifications = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AvatarId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Levels = table.Column<string>(type: "nvarchar(19)", maxLength: 19, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherProfileSnapshots", x => x.Id);
                    table.UniqueConstraint("AK_TeacherProfileSnapshots_ProfileId_Id", x => new { x.ProfileId, x.Id });
                    table.CheckConstraint("CK_TeacherProfileSnapshots_Outcome", "[Outcome] IN ('Approved','Rejected','Returned')");
                    table.ForeignKey(
                        name: "FK_TeacherProfileSnapshots_AspNetUsers_ReviewerId",
                        column: x => x.ReviewerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherProfileSnapshots_TeacherProfileAvatars_AvatarId",
                        column: x => x.AvatarId,
                        principalSchema: "identity",
                        principalTable: "TeacherProfileAvatars",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeacherPublicProfiles",
                schema: "identity",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Introduction = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Specialties = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Experience = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Qualifications = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AvatarId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Levels = table.Column<string>(type: "nvarchar(19)", maxLength: 19, nullable: false),
                    ReviewReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ApprovedSnapshotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VisibleEpoch = table.Column<long>(type: "bigint", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherPublicProfiles", x => x.Id);
                    table.CheckConstraint("CK_TeacherPublicProfiles_Status", "[Status] IN ('Draft','Pending','Approved','Rejected','Returned')");
                    table.CheckConstraint("CK_TeacherPublicProfiles_Visible", "[VisibleEpoch] IS NULL OR ([VisibleEpoch]>=0 AND [ApprovedSnapshotId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_TeacherPublicProfiles_TeacherAccountLinks_TeacherId",
                        column: x => x.TeacherId,
                        principalSchema: "identity",
                        principalTable: "TeacherAccountLinks",
                        principalColumn: "TeacherId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherPublicProfiles_TeacherProfileAvatars_AvatarId",
                        column: x => x.AvatarId,
                        principalSchema: "identity",
                        principalTable: "TeacherProfileAvatars",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeacherPublicProfiles_TeacherProfileSnapshots_Id_ApprovedSnapshotId",
                        columns: x => new { x.Id, x.ApprovedSnapshotId },
                        principalSchema: "identity",
                        principalTable: "TeacherProfileSnapshots",
                        principalColumns: new[] { "ProfileId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "content",
                table: "Topics",
                columns: new[] { "Id", "Name", "Slug" },
                values: new object[,]
                {
                    { new Guid("24b888f2-9264-4885-87f5-d62b65d8d211"), "Reading", "reading" },
                    { new Guid("318281e2-b1f3-464d-ba12-be2528166eeb"), "Speaking", "speaking" },
                    { new Guid("48bbe108-0f19-400d-81e6-db22a313c637"), "Travel", "travel" },
                    { new Guid("54c48f70-02ba-49c2-b91d-5c09c2fbcecb"), "Listening", "listening" },
                    { new Guid("574b9de6-8705-45dc-960b-5a1dc37002e2"), "Grammar", "grammar" },
                    { new Guid("aec8acef-eafd-4dc4-a43a-b2f9057db846"), "Pronunciation", "pronunciation" },
                    { new Guid("d175a7d4-748d-4498-bdbe-32062fbd1cd1"), "Vocabulary", "vocabulary" },
                    { new Guid("fa8a39c3-8913-49f2-bf79-40e33befb347"), "Writing", "writing" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountStates_SuspendedBy",
                schema: "identity",
                table: "AccountStates",
                column: "SuspendedBy");

            migrationBuilder.CreateIndex(
                name: "IX_AccountSuspensionEvents_ActorId",
                schema: "governance",
                table: "AccountSuspensionEvents",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountSuspensionEvents_UserId_Revision",
                schema: "governance",
                table: "AccountSuspensionEvents",
                columns: new[] { "UserId", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdminMfaSessions_ChallengeId",
                schema: "identity",
                table: "AdminMfaSessions",
                column: "ChallengeId",
                unique: true,
                filter: "[ChallengeId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AdminMfaSessions_UserId",
                schema: "identity",
                table: "AdminMfaSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AnswerSubmissions_SessionId_BlockId",
                schema: "learning",
                table: "AnswerSubmissions",
                columns: new[] { "SessionId", "BlockId" });

            migrationBuilder.CreateIndex(
                name: "UX_AnswerSubmissions_Session_Exercise_Attempt",
                schema: "learning",
                table: "AnswerSubmissions",
                columns: new[] { "SessionId", "ExerciseId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_AnswerSubmissions_Session_Key",
                schema: "learning",
                table: "AnswerSubmissions",
                columns: new[] { "SessionId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail",
                unique: true,
                filter: "[NormalizedEmail] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentBatches_TeacherId",
                schema: "academic",
                table: "AssignmentBatches",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_AuthorId_DueAt",
                schema: "academic",
                table: "Assignments",
                columns: new[] { "AuthorId", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_BatchId_LearnerId_ActivityId",
                schema: "academic",
                table: "Assignments",
                columns: new[] { "BatchId", "LearnerId", "ActivityId" },
                unique: true,
                filter: "[BatchId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_CourseVersionId",
                schema: "academic",
                table: "Assignments",
                column: "CourseVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_LearnerId_DueAt",
                schema: "academic",
                table: "Assignments",
                columns: new[] { "LearnerId", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_LessonId",
                schema: "academic",
                table: "Assignments",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActorId_OccurredAt",
                schema: "governance",
                table: "AuditLogs",
                columns: new[] { "ActorId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_OccurredAt_Id",
                schema: "governance",
                table: "AuditLogs",
                columns: new[] { "OccurredAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_TargetType_TargetId_OccurredAt",
                schema: "governance",
                table: "AuditLogs",
                columns: new[] { "TargetType", "TargetId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ContentBlocks_LessonId_Position",
                schema: "content",
                table: "ContentBlocks",
                columns: new[] { "LessonId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseContributors_OriginVersionId",
                schema: "content",
                table: "CourseContributors",
                column: "OriginVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseContributors_UserId",
                schema: "content",
                table: "CourseContributors",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviewReceipts_ReviewId_UserId_CourseId",
                schema: "governance",
                table: "CourseReviewReceipts",
                columns: new[] { "ReviewId", "UserId", "CourseId" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviewReceipts_UserId_CreatedAt",
                schema: "governance",
                table: "CourseReviewReceipts",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviews_CourseId_IntakeVersionId",
                schema: "governance",
                table: "CourseReviews",
                columns: new[] { "CourseId", "IntakeVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviews_CourseId_Rating",
                schema: "governance",
                table: "CourseReviews",
                columns: new[] { "CourseId", "Rating" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviews_UserId_CourseId",
                schema: "governance",
                table: "CourseReviews",
                columns: new[] { "UserId", "CourseId" },
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "IX_CourseVersions_AuthorId",
                schema: "content",
                table: "CourseVersions",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseVersions_CourseId_BasedOnVersionId",
                schema: "content",
                table: "CourseVersions",
                columns: new[] { "CourseId", "BasedOnVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseVersions_CourseId_Number",
                schema: "content",
                table: "CourseVersions",
                columns: new[] { "CourseId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseVersions_Status_PublishedAt",
                schema: "content",
                table: "CourseVersions",
                columns: new[] { "Status", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumChapters_CurriculumVersionId_LogicalId",
                schema: "learning",
                table: "CurriculumChapters",
                columns: new[] { "CurriculumVersionId", "LogicalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumChapters_CurriculumVersionId_Position",
                schema: "learning",
                table: "CurriculumChapters",
                columns: new[] { "CurriculumVersionId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumItems_ChapterId_Position",
                schema: "learning",
                table: "CurriculumItems",
                columns: new[] { "ChapterId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumItems_CourseVersionId_LessonId",
                schema: "learning",
                table: "CurriculumItems",
                columns: new[] { "CourseVersionId", "LessonId" });

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumItems_CurriculumVersionId_ChapterId",
                schema: "learning",
                table: "CurriculumItems",
                columns: new[] { "CurriculumVersionId", "ChapterId" });

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumItems_CurriculumVersionId_LogicalId",
                schema: "learning",
                table: "CurriculumItems",
                columns: new[] { "CurriculumVersionId", "LogicalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumItems_VocabularyCollectionId_VocabularyGroupId",
                schema: "learning",
                table: "CurriculumItems",
                columns: new[] { "VocabularyCollectionId", "VocabularyGroupId" });

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumVersions_PathId_Number",
                schema: "learning",
                table: "CurriculumVersions",
                columns: new[] { "PathId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyPlanReceipts_PlanId_LearnerId",
                schema: "engagement",
                table: "DailyPlanReceipts",
                columns: new[] { "PlanId", "LearnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_DailyPlans_LearnerId_Date",
                schema: "engagement",
                table: "DailyPlans",
                columns: new[] { "LearnerId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyPlans_StudyDayId",
                schema: "engagement",
                table: "DailyPlans",
                column: "StudyDayId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionComments_AuthorId",
                schema: "academic",
                table: "DiscussionComments",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionComments_CourseVersionId_LessonId_ParentId_CreatedAt",
                schema: "academic",
                table: "DiscussionComments",
                columns: new[] { "CourseVersionId", "LessonId", "ParentId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionComments_LessonId",
                schema: "academic",
                table: "DiscussionComments",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionComments_ParentId",
                schema: "academic",
                table: "DiscussionComments",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionReports_CommentId_ReporterId",
                schema: "academic",
                table: "DiscussionReports",
                columns: new[] { "CommentId", "ReporterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionReports_ModeratorId",
                schema: "academic",
                table: "DiscussionReports",
                column: "ModeratorId");

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionReports_ReporterId",
                schema: "academic",
                table: "DiscussionReports",
                column: "ReporterId");

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionReports_ResolvedAt_CreatedAt",
                schema: "academic",
                table: "DiscussionReports",
                columns: new[] { "ResolvedAt", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_CourseVersionId",
                schema: "learning",
                table: "Enrollments",
                column: "CourseVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_UserId_CourseVersionId",
                schema: "learning",
                table: "Enrollments",
                columns: new[] { "UserId", "CourseVersionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_UserId_Status_EnrolledAt",
                schema: "learning",
                table: "Enrollments",
                columns: new[] { "UserId", "Status", "EnrolledAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_BlockId",
                schema: "content",
                table: "Exercises",
                column: "BlockId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GovernedRoleGrants_GrantedBy",
                schema: "identity",
                table: "GovernedRoleGrants",
                column: "GrantedBy");

            migrationBuilder.CreateIndex(
                name: "IX_LeaderboardModerationEvents_ActorId_RequestId",
                schema: "engagement",
                table: "LeaderboardModerationEvents",
                columns: new[] { "ActorId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeaderboardModerationEvents_LearnerId_PreviousEventId",
                schema: "engagement",
                table: "LeaderboardModerationEvents",
                columns: new[] { "LearnerId", "PreviousEventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LearnerPathSelections_CurriculumVersionId",
                schema: "learning",
                table: "LearnerPathSelections",
                column: "CurriculumVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_LearnerPathSelections_LearnerId",
                schema: "learning",
                table: "LearnerPathSelections",
                column: "LearnerId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LearnerPathSelections_LearnerId_SelectedAt_Id",
                schema: "learning",
                table: "LearnerPathSelections",
                columns: new[] { "LearnerId", "SelectedAt", "Id" });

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
                name: "IX_LearningRelationships_CourseVersionId",
                schema: "learning",
                table: "LearningRelationships",
                column: "CourseVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_EndedBy",
                schema: "learning",
                table: "LearningRelationships",
                column: "EndedBy");

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_EnrollmentId",
                schema: "learning",
                table: "LearningRelationships",
                column: "EnrollmentId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_EnrollmentId_LearnerId_CourseVersionId",
                schema: "learning",
                table: "LearningRelationships",
                columns: new[] { "EnrollmentId", "LearnerId", "CourseVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_JoinRequestId",
                schema: "learning",
                table: "LearningRelationships",
                column: "JoinRequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_LearnerId_ActivatedAt_Id",
                schema: "learning",
                table: "LearningRelationships",
                columns: new[] { "LearnerId", "ActivatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_OfferingId_EndedAt",
                schema: "learning",
                table: "LearningRelationships",
                columns: new[] { "OfferingId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_OfferingId_TeacherId",
                schema: "learning",
                table: "LearningRelationships",
                columns: new[] { "OfferingId", "TeacherId" });

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_TeacherId_EndedAt_ActivatedAt_Id",
                schema: "learning",
                table: "LearningRelationships",
                columns: new[] { "TeacherId", "EndedAt", "ActivatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_TransferFromRelationshipId",
                schema: "learning",
                table: "LearningRelationships",
                column: "TransferFromRelationshipId",
                unique: true,
                filter: "[TransferFromRelationshipId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LearningRelationships_TransferFromRelationshipId_EnrollmentId",
                schema: "learning",
                table: "LearningRelationships",
                columns: new[] { "TransferFromRelationshipId", "EnrollmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_CourseVersionId_LogicalId",
                schema: "content",
                table: "Lessons",
                columns: new[] { "CourseVersionId", "LogicalId" },
                unique: true,
                filter: "[LogicalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_SectionId_Position",
                schema: "content",
                table: "Lessons",
                columns: new[] { "SectionId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MediaAssets_ObjectKey",
                schema: "content",
                table: "MediaAssets",
                column: "ObjectKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MediaAssets_OwnerId",
                schema: "content",
                table: "MediaAssets",
                column: "OwnerId");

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

            migrationBuilder.CreateIndex(
                name: "IX_ReportModeratorScopes_CourseId_AnchorVersionId",
                schema: "governance",
                table: "ReportModeratorScopes",
                columns: new[] { "CourseId", "AnchorVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReportModeratorScopes_GrantedBy",
                schema: "governance",
                table: "ReportModeratorScopes",
                column: "GrantedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ReportMutationReceipts_ReportId",
                schema: "governance",
                table: "ReportMutationReceipts",
                column: "ReportId");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_AssigneeId",
                schema: "governance",
                table: "Reports",
                column: "AssigneeId");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_CourseId_Stage_CreatedAt_Id",
                schema: "governance",
                table: "Reports",
                columns: new[] { "CourseId", "Stage", "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Reports_CourseId_TargetVersionId",
                schema: "governance",
                table: "Reports",
                columns: new[] { "CourseId", "TargetVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Reports_RelationshipId_TargetVersionId",
                schema: "governance",
                table: "Reports",
                columns: new[] { "RelationshipId", "TargetVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Reports_ReporterId_CreatedAt",
                schema: "governance",
                table: "Reports",
                columns: new[] { "ReporterId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Reports_ReporterId_RequestKey",
                schema: "governance",
                table: "Reports",
                columns: new[] { "ReporterId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReviewLogs_LearnerVocabularyId_PreviousRevision",
                schema: "retention",
                table: "ReviewLogs",
                columns: new[] { "LearnerVocabularyId", "PreviousRevision" },
                unique: true,
                filter: "[PreviousRevision] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewLogs_LearnerVocabularyId_ReviewedAt_Id",
                schema: "retention",
                table: "ReviewLogs",
                columns: new[] { "LearnerVocabularyId", "ReviewedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "UX_ReviewLogs_Item_RequestKey",
                schema: "retention",
                table: "ReviewLogs",
                columns: new[] { "LearnerVocabularyId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_AssignedReviewerId",
                schema: "content",
                table: "ReviewRequests",
                column: "AssignedReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_CourseVersionId",
                schema: "content",
                table: "ReviewRequests",
                column: "CourseVersionId",
                unique: true,
                filter: "[DecidedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_CourseVersionId_Round",
                schema: "content",
                table: "ReviewRequests",
                columns: new[] { "CourseVersionId", "Round" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_DecidedBy",
                schema: "content",
                table: "ReviewRequests",
                column: "DecidedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_Status_SubmittedAt_Id",
                schema: "content",
                table: "ReviewRequests",
                columns: new[] { "Status", "SubmittedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ReviewRequests_SubmittedBy",
                schema: "content",
                table: "ReviewRequests",
                column: "SubmittedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewSubmissionAudits_ActorId",
                schema: "content",
                table: "ReviewSubmissionAudits",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_CourseVersionId_LogicalId",
                schema: "content",
                table: "Sections",
                columns: new[] { "CourseVersionId", "LogicalId" },
                unique: true,
                filter: "[LogicalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Sections_CourseVersionId_Position",
                schema: "content",
                table: "Sections",
                columns: new[] { "CourseVersionId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SessionActivities_SessionId_ExerciseId",
                schema: "learning",
                table: "SessionActivities",
                columns: new[] { "SessionId", "ExerciseId" },
                unique: true,
                filter: "[ExerciseId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SessionActivities_SessionId_Position",
                schema: "learning",
                table: "SessionActivities",
                columns: new[] { "SessionId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_SessionActivities_AcknowledgmentKey",
                schema: "learning",
                table: "SessionActivities",
                columns: new[] { "SessionId", "AcknowledgmentKey" },
                unique: true,
                filter: "[AcknowledgmentKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SessionAssistance_SessionId_BlockId",
                schema: "learning",
                table: "SessionAssistance",
                columns: new[] { "SessionId", "BlockId" });

            migrationBuilder.CreateIndex(
                name: "UX_SessionAssistance_RequestKey",
                schema: "learning",
                table: "SessionAssistance",
                columns: new[] { "SessionId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_LearnerId_UpdatedAt",
                schema: "academic",
                table: "Sessions",
                columns: new[] { "LearnerId", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_CourseVersionId_LessonId",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "CourseVersionId", "LessonId" });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_EnrollmentId_CourseVersionId",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "EnrollmentId", "CourseVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_EnrollmentId_LessonId",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "EnrollmentId", "LessonId" },
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_EnrollmentId_LessonId_Status_UpdatedAt_Id",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "EnrollmentId", "LessonId", "Status", "UpdatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_EnrollmentId_StartRequestKey",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "EnrollmentId", "StartRequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_ScorePolicyId",
                schema: "learning",
                table: "Sessions",
                column: "ScorePolicyId");

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_Status_LastActivityAt_Id",
                schema: "learning",
                table: "Sessions",
                columns: new[] { "Status", "LastActivityAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_SessionStartRequests_EnrollmentId_RequestKey",
                schema: "learning",
                table: "SessionStartRequests",
                columns: new[] { "EnrollmentId", "RequestKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SessionStartRequests_SessionId",
                schema: "learning",
                table: "SessionStartRequests",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyDayIntervals_StudyDayId",
                schema: "engagement",
                table: "StudyDayIntervals",
                column: "StudyDayId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyDays_LearnerId_Date",
                schema: "engagement",
                table: "StudyDays",
                columns: new[] { "LearnerId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyDays_LearnerId_EndUtc",
                schema: "engagement",
                table: "StudyDays",
                columns: new[] { "LearnerId", "EndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyDays_QualifyingReviewLogId",
                schema: "engagement",
                table: "StudyDays",
                column: "QualifyingReviewLogId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyDays_QualifyingSessionId",
                schema: "engagement",
                table: "StudyDays",
                column: "QualifyingSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyMaterials_Module",
                schema: "academic",
                table: "StudyMaterials",
                column: "Module");

            migrationBuilder.CreateIndex(
                name: "IX_StudyMaterials_VocabularyEntryId",
                schema: "academic",
                table: "StudyMaterials",
                column: "VocabularyEntryId",
                unique: true,
                filter: "[VocabularyEntryId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAccountLinks_LearnerId_LearnerKind",
                schema: "identity",
                table: "TeacherAccountLinks",
                columns: new[] { "LearnerId", "LearnerKind" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAccountLinks_TeacherId",
                schema: "identity",
                table: "TeacherAccountLinks",
                column: "TeacherId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAccountLinks_TeacherId_TeacherKind",
                schema: "identity",
                table: "TeacherAccountLinks",
                columns: new[] { "TeacherId", "TeacherKind" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherActivationGrants_ConsumedRequestId",
                schema: "identity",
                table: "TeacherActivationGrants",
                column: "ConsumedRequestId",
                unique: true,
                filter: "[ConsumedRequestId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherActivationGrants_IssuedBy",
                schema: "identity",
                table: "TeacherActivationGrants",
                column: "IssuedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherActivationGrants_LearnerId_TeacherId",
                schema: "identity",
                table: "TeacherActivationGrants",
                columns: new[] { "LearnerId", "TeacherId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherActivationGrants_TeacherId",
                schema: "identity",
                table: "TeacherActivationGrants",
                column: "TeacherId",
                unique: true,
                filter: "[ConsumedAt] IS NULL AND [RevokedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAnalyticsSeals_SealedBy",
                schema: "content",
                table: "TeacherAnalyticsSeals",
                column: "SealedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_ApplicantLearnerId",
                schema: "identity",
                table: "TeacherApplications",
                column: "ApplicantLearnerId",
                unique: true,
                filter: "[Status] = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_ApplicantLearnerId_PreviousApplicationId",
                schema: "identity",
                table: "TeacherApplications",
                columns: new[] { "ApplicantLearnerId", "PreviousApplicationId" },
                unique: true,
                filter: "[PreviousApplicationId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_DecidedBy",
                schema: "identity",
                table: "TeacherApplications",
                column: "DecidedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_OneRoot",
                schema: "identity",
                table: "TeacherApplications",
                columns: new[] { "ApplicantLearnerId", "PreviousApplicationId" },
                unique: true,
                filter: "[PreviousApplicationId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_PreviousApplicationId_ApplicantLearnerId",
                schema: "identity",
                table: "TeacherApplications",
                columns: new[] { "PreviousApplicationId", "ApplicantLearnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherApplications_Status_SubmittedAt_Id",
                schema: "identity",
                table: "TeacherApplications",
                columns: new[] { "Status", "SubmittedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_CourseVersionId_LessonId",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "CourseVersionId", "LessonId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_EnrollmentId_DueAt_Id",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "EnrollmentId", "DueAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_PreviousAssignmentId",
                schema: "learning",
                table: "TeacherAssignments",
                column: "PreviousAssignmentId",
                unique: true,
                filter: "[PreviousAssignmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_PreviousAssignmentId_RelationshipId_LessonId",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "PreviousAssignmentId", "RelationshipId", "LessonId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_RelationshipId_AssignedAt_Id",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "RelationshipId", "AssignedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_RelationshipId_EnrollmentId_CourseVersionId",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "RelationshipId", "EnrollmentId", "CourseVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherAssignments_RelationshipId_LessonId",
                schema: "learning",
                table: "TeacherAssignments",
                columns: new[] { "RelationshipId", "LessonId" },
                unique: true,
                filter: "[PreviousAssignmentId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherCourseScopes_ChangedBy",
                schema: "content",
                table: "TeacherCourseScopes",
                column: "ChangedBy");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherCourseScopes_CourseId_AnchorVersionId",
                schema: "content",
                table: "TeacherCourseScopes",
                columns: new[] { "CourseId", "AnchorVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherCourseScopes_CourseId_TeacherId",
                schema: "content",
                table: "TeacherCourseScopes",
                columns: new[] { "CourseId", "TeacherId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherDecisionReceipts_ActorId",
                schema: "identity",
                table: "TeacherDecisionReceipts",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherDecisionReceipts_RequestId",
                schema: "identity",
                table: "TeacherDecisionReceipts",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherDecisionReceipts_TeacherId",
                schema: "identity",
                table: "TeacherDecisionReceipts",
                column: "TeacherId",
                unique: true,
                filter: "[TeacherId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherOfferings_TeacherId_CourseId",
                schema: "learning",
                table: "TeacherOfferings",
                columns: new[] { "TeacherId", "CourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPartnershipNotices_ApplicationId_LearnerId",
                schema: "identity",
                table: "TeacherPartnershipNotices",
                columns: new[] { "ApplicationId", "LearnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPartnershipNotices_LearnerId_OccurredAt_Id",
                schema: "identity",
                table: "TeacherPartnershipNotices",
                columns: new[] { "LearnerId", "OccurredAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherProfileSnapshots_AvatarId",
                schema: "identity",
                table: "TeacherProfileSnapshots",
                column: "AvatarId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherProfileSnapshots_ProfileId_SubmittedRevision",
                schema: "identity",
                table: "TeacherProfileSnapshots",
                columns: new[] { "ProfileId", "SubmittedRevision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherProfileSnapshots_ReviewerId",
                schema: "identity",
                table: "TeacherProfileSnapshots",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPublicProfiles_AvatarId",
                schema: "identity",
                table: "TeacherPublicProfiles",
                column: "AvatarId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPublicProfiles_Id_ApprovedSnapshotId",
                schema: "identity",
                table: "TeacherPublicProfiles",
                columns: new[] { "Id", "ApprovedSnapshotId" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPublicProfiles_Status_SubmittedAt_Id",
                schema: "identity",
                table: "TeacherPublicProfiles",
                columns: new[] { "Status", "SubmittedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPublicProfiles_TeacherId",
                schema: "identity",
                table: "TeacherPublicProfiles",
                column: "TeacherId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherQuestions_AudioAssetId",
                schema: "academic",
                table: "TeacherQuestions",
                column: "AudioAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherQuestions_TeacherId_ArchivedAt_UpdatedAt",
                schema: "academic",
                table: "TeacherQuestions",
                columns: new[] { "TeacherId", "ArchivedAt", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Topics_Slug",
                schema: "content",
                table: "Topics",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VersionTopics_TopicId",
                schema: "content",
                table: "VersionTopics",
                column: "TopicId");

            migrationBuilder.CreateIndex(
                name: "IX_VideoAttachments_CaptionsAssetId",
                schema: "content",
                table: "VideoAttachments",
                column: "CaptionsAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_VideoAttachments_TranscriptAssetId",
                schema: "content",
                table: "VideoAttachments",
                column: "TranscriptAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_VideoAttachments_VideoAssetId",
                schema: "content",
                table: "VideoAttachments",
                column: "VideoAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyCollections_Slug",
                schema: "retention",
                table: "VocabularyCollections",
                column: "Slug",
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

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyGroupEntries_EntryId",
                schema: "retention",
                table: "VocabularyGroupEntries",
                column: "EntryId");

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyGroupEntries_GroupId_Position",
                schema: "retention",
                table: "VocabularyGroupEntries",
                columns: new[] { "GroupId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyGroups_CollectionId_Position",
                schema: "retention",
                table: "VocabularyGroups",
                columns: new[] { "CollectionId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyGroups_TopicId",
                schema: "retention",
                table: "VocabularyGroups",
                column: "TopicId");

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_AcademicSessionId",
                schema: "engagement",
                table: "XpLedger",
                column: "AcademicSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_LearnerId_SourceKey",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "LearnerId", "SourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_LearnerId_StudyDayId",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "LearnerId", "StudyDayId" });

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_ModeratedBy_ModerationRequestId",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "ModeratedBy", "ModerationRequestId" },
                unique: true,
                filter: "[ModeratedBy] IS NOT NULL AND [ModerationRequestId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_OccurredAt_Id",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "OccurredAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_OriginalGrantId",
                schema: "engagement",
                table: "XpLedger",
                column: "OriginalGrantId",
                unique: true,
                filter: "[OriginalGrantId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_OriginalGrantId_LearnerId_OriginalGrantDelta_OccurredAt",
                schema: "engagement",
                table: "XpLedger",
                columns: new[] { "OriginalGrantId", "LearnerId", "OriginalGrantDelta", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_ReviewLogId",
                schema: "engagement",
                table: "XpLedger",
                column: "ReviewLogId");

            migrationBuilder.CreateIndex(
                name: "IX_XpLedger_SessionId",
                schema: "engagement",
                table: "XpLedger",
                column: "SessionId");

            migrationBuilder.AddForeignKey(
                name: "FK_TeacherProfileSnapshots_TeacherPublicProfiles_ProfileId",
                schema: "identity",
                table: "TeacherProfileSnapshots",
                column: "ProfileId",
                principalSchema: "identity",
                principalTable: "TeacherPublicProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Required initialization carried forward from the former development chain.
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WITH (UPDLOCK, HOLDLOCK)
                    WHERE NormalizedName = N'LEARNER')
                BEGIN
                    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
                    VALUES (NEWID(), N'Learner', N'LEARNER', CONVERT(nvarchar(36), NEWID()));
                END;
                """
            );

            migrationBuilder.Sql(
                """
                DECLARE @now datetimeoffset = TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00');
                INSERT ops.PolicyVersions (Id,PolicyType,VersionNumber,SchemaVersion,PassThreshold,Status,CreatedBy,CreatedAt,ApprovedBy,ApprovedAt,EffectiveAt,RetiredAt,Revision)
                VALUES ('86df126a-470f-4d41-9a40-14c5a088ab17','GlobalScoringThreshold',1,1,80,'Active',NULL,@now,NULL,@now,@now,NULL,NEWID());
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountStates_AspNetUsers_SuspendedBy",
                schema: "identity",
                table: "AccountStates");

            migrationBuilder.DropForeignKey(
                name: "FK_AccountStates_AspNetUsers_UserId",
                schema: "identity",
                table: "AccountStates");

            migrationBuilder.DropForeignKey(
                name: "FK_TeacherProfileSnapshots_AspNetUsers_ReviewerId",
                schema: "identity",
                table: "TeacherProfileSnapshots");

            migrationBuilder.DropForeignKey(
                name: "FK_TeacherAccountLinks_AccountStates_LearnerId_LearnerKind",
                schema: "identity",
                table: "TeacherAccountLinks");

            migrationBuilder.DropForeignKey(
                name: "FK_TeacherAccountLinks_AccountStates_TeacherId_TeacherKind",
                schema: "identity",
                table: "TeacherAccountLinks");

            migrationBuilder.DropForeignKey(
                name: "FK_TeacherPublicProfiles_TeacherAccountLinks_TeacherId",
                schema: "identity",
                table: "TeacherPublicProfiles");

            migrationBuilder.DropForeignKey(
                name: "FK_TeacherProfileSnapshots_TeacherProfileAvatars_AvatarId",
                schema: "identity",
                table: "TeacherProfileSnapshots");

            migrationBuilder.DropForeignKey(
                name: "FK_TeacherPublicProfiles_TeacherProfileAvatars_AvatarId",
                schema: "identity",
                table: "TeacherPublicProfiles");

            migrationBuilder.DropForeignKey(
                name: "FK_TeacherProfileSnapshots_TeacherPublicProfiles_ProfileId",
                schema: "identity",
                table: "TeacherProfileSnapshots");

            migrationBuilder.DropTable(
                name: "AccountGovernanceStates",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "AccountSuspensionEvents",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "AdminMfaFactors",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "AdminMfaSessions",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "AdminMfaThrottles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "AnswerSubmissions",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "Assignments",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "AuditLogs",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "CourseContributors",
                schema: "content");

            migrationBuilder.DropTable(
                name: "CourseReviewReceipts",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "CourseVersionAccessBlocks",
                schema: "content");

            migrationBuilder.DropTable(
                name: "CurriculumItems",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "DailyPlanReceipts",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "DiscussionReports",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "Exercises",
                schema: "content");

            migrationBuilder.DropTable(
                name: "GovernedRoleGrants",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "LeaderboardModerationEvents",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "LearnerAvatars",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "LearnerPathSelections",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "Learners",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "LearningProfiles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "LegacyReviewEvidence",
                schema: "content");

            migrationBuilder.DropTable(
                name: "PrivateMediaPayloads",
                schema: "content");

            migrationBuilder.DropTable(
                name: "Publications",
                schema: "content");

            migrationBuilder.DropTable(
                name: "ReportModeratorScopes",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "ReportMutationReceipts",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "ReviewSubmissionAudits",
                schema: "content");

            migrationBuilder.DropTable(
                name: "RoleStates",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "SessionAssistance",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "SessionStartRequests",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "SessionStudyObservations",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "Site",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "StudyDayIntervals",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "StudyMaterials",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "TeacherActivationGrants",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "TeacherAnalyticsSeals",
                schema: "content");

            migrationBuilder.DropTable(
                name: "TeacherAssignments",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "TeacherCourseScopes",
                schema: "content");

            migrationBuilder.DropTable(
                name: "TeacherDecisionReceipts",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "TeacherPartnershipNotices",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "TeacherQuestions",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "VersionTopics",
                schema: "content");

            migrationBuilder.DropTable(
                name: "VideoAttachments",
                schema: "content");

            migrationBuilder.DropTable(
                name: "VocabularyGroupEntries",
                schema: "retention");

            migrationBuilder.DropTable(
                name: "XpLedger",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "AssignmentBatches",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "CourseReviews",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "CurriculumChapters",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "DailyPlans",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "DiscussionComments",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "Reports",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "ReviewRequests",
                schema: "content");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "SessionActivities",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "TeacherApplications",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "ContentBlocks",
                schema: "content");

            migrationBuilder.DropTable(
                name: "MediaAssets",
                schema: "content");

            migrationBuilder.DropTable(
                name: "VocabularyGroups",
                schema: "retention");

            migrationBuilder.DropTable(
                name: "Sessions",
                schema: "academic");

            migrationBuilder.DropTable(
                name: "CurriculumVersions",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "StudyDays",
                schema: "engagement");

            migrationBuilder.DropTable(
                name: "LearningRelationships",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "Topics",
                schema: "content");

            migrationBuilder.DropTable(
                name: "VocabularyCollections",
                schema: "retention");

            migrationBuilder.DropTable(
                name: "ReviewLogs",
                schema: "retention");

            migrationBuilder.DropTable(
                name: "SessionCompletions",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "TeacherOfferings",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "LearnerVocabulary",
                schema: "retention");

            migrationBuilder.DropTable(
                name: "Sessions",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "VocabularyEntries",
                schema: "retention");

            migrationBuilder.DropTable(
                name: "Enrollments",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "Lessons",
                schema: "content");

            migrationBuilder.DropTable(
                name: "PolicyVersions",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "Sections",
                schema: "content");

            migrationBuilder.DropTable(
                name: "CourseVersions",
                schema: "content");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "AccountStates",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "TeacherAccountLinks",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "TeacherProfileAvatars",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "TeacherPublicProfiles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "TeacherProfileSnapshots",
                schema: "identity");
        }
    }
}
