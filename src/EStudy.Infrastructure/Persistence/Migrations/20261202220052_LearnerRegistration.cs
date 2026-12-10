using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LearnerRegistration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "identity");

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

            // Data migration: reuse existing normalized Learner role and preserve all
            // existing IDs, grants and memberships. No EF model-managed role seed.
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WITH (UPDLOCK, HOLDLOCK)
                    WHERE NormalizedName = N'LEARNER')
                BEGIN
                    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
                    VALUES (NEWID(), N'Learner', N'LEARNER', CONVERT(nvarchar(36), NEWID()));
                END;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_AccountStates_SuspendedBy",
                schema: "identity",
                table: "AccountStates",
                column: "SuspendedBy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Never delete a role (including one inserted by Up): it may have pre-existing or new memberships.
            migrationBuilder.DropTable(
                name: "AccountStates",
                schema: "identity");
        }
    }
}
