using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminMfa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [identity].[AdminMfaFactors]) OR EXISTS (SELECT 1 FROM [identity].[AdminMfaSessions]) OR EXISTS (SELECT 1 FROM [identity].[AdminMfaThrottles]) THROW 51087, 'MFA security state exists; use roll-forward remediation.', 1;");
            migrationBuilder.DropTable(
                name: "AdminMfaFactors",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "AdminMfaSessions",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "AdminMfaThrottles",
                schema: "identity");
        }
    }
}
