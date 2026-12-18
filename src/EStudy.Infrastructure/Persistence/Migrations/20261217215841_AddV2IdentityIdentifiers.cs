using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddV2IdentityIdentifiers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Handle",
                schema: "identity",
                table: "AccountStates",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PublicCode",
                schema: "identity",
                table: "AccountStates",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.Sql(
                """
                WITH numbered AS (
                    SELECT UserId,
                        RIGHT('00000000' + CONVERT(varchar(8), ROW_NUMBER() OVER (ORDER BY UserId)), 8) AS Code
                    FROM [identity].[AccountStates]
                )
                UPDATE state
                SET PublicCode = numbered.Code
                FROM [identity].[AccountStates] AS state
                JOIN numbered ON numbered.UserId = state.UserId;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "PublicCode",
                schema: "identity",
                table: "AccountStates",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AccountStates_Handle",
                schema: "identity",
                table: "AccountStates",
                column: "Handle",
                unique: true,
                filter: "[Handle] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AccountStates_PublicCode",
                schema: "identity",
                table: "AccountStates",
                column: "PublicCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AccountStates_Handle",
                schema: "identity",
                table: "AccountStates");

            migrationBuilder.DropIndex(
                name: "IX_AccountStates_PublicCode",
                schema: "identity",
                table: "AccountStates");

            migrationBuilder.DropColumn(
                name: "Handle",
                schema: "identity",
                table: "AccountStates");

            migrationBuilder.DropColumn(
                name: "PublicCode",
                schema: "identity",
                table: "AccountStates");
        }
    }
}
