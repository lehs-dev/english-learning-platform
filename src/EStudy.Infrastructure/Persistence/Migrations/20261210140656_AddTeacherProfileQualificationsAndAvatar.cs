using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherProfileQualificationsAndAvatar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AvatarId",
                schema: "identity",
                table: "TeacherPublicProfiles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Qualifications",
                schema: "identity",
                table: "TeacherPublicProfiles",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AvatarId",
                schema: "identity",
                table: "TeacherProfileSnapshots",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Qualifications",
                schema: "identity",
                table: "TeacherProfileSnapshots",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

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

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPublicProfiles_AvatarId",
                schema: "identity",
                table: "TeacherPublicProfiles",
                column: "AvatarId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherProfileSnapshots_AvatarId",
                schema: "identity",
                table: "TeacherProfileSnapshots",
                column: "AvatarId");

            migrationBuilder.AddForeignKey(
                name: "FK_TeacherProfileSnapshots_TeacherProfileAvatars_AvatarId",
                schema: "identity",
                table: "TeacherProfileSnapshots",
                column: "AvatarId",
                principalSchema: "identity",
                principalTable: "TeacherProfileAvatars",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TeacherPublicProfiles_TeacherProfileAvatars_AvatarId",
                schema: "identity",
                table: "TeacherPublicProfiles",
                column: "AvatarId",
                principalSchema: "identity",
                principalTable: "TeacherProfileAvatars",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TeacherProfileSnapshots_TeacherProfileAvatars_AvatarId",
                schema: "identity",
                table: "TeacherProfileSnapshots");

            migrationBuilder.DropForeignKey(
                name: "FK_TeacherPublicProfiles_TeacherProfileAvatars_AvatarId",
                schema: "identity",
                table: "TeacherPublicProfiles");

            migrationBuilder.DropTable(
                name: "TeacherProfileAvatars",
                schema: "identity");

            migrationBuilder.DropIndex(
                name: "IX_TeacherPublicProfiles_AvatarId",
                schema: "identity",
                table: "TeacherPublicProfiles");

            migrationBuilder.DropIndex(
                name: "IX_TeacherProfileSnapshots_AvatarId",
                schema: "identity",
                table: "TeacherProfileSnapshots");

            migrationBuilder.DropColumn(
                name: "AvatarId",
                schema: "identity",
                table: "TeacherPublicProfiles");

            migrationBuilder.DropColumn(
                name: "Qualifications",
                schema: "identity",
                table: "TeacherPublicProfiles");

            migrationBuilder.DropColumn(
                name: "AvatarId",
                schema: "identity",
                table: "TeacherProfileSnapshots");

            migrationBuilder.DropColumn(
                name: "Qualifications",
                schema: "identity",
                table: "TeacherProfileSnapshots");
        }
    }
}
