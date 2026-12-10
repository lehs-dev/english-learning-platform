using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddIdentityGovernance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
                name: "IX_GovernedRoleGrants_GrantedBy",
                schema: "identity",
                table: "GovernedRoleGrants",
                column: "GrantedBy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Never erase committed security epochs, grants or audit history on downgrade.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM identity.AccountGovernanceStates)
                   OR EXISTS (SELECT 1 FROM identity.GovernedRoleGrants)
                   OR EXISTS (SELECT 1 FROM identity.RoleStates)
                   OR EXISTS (SELECT 1 FROM governance.AccountSuspensionEvents)
                    THROW 51076, 'Governance data exists; use reviewed recovery instead of downgrade.', 1;
                """);

            migrationBuilder.DropTable(
                name: "AccountGovernanceStates",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "AccountSuspensionEvents",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "GovernedRoleGrants",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "RoleStates",
                schema: "identity");
        }
    }
}
