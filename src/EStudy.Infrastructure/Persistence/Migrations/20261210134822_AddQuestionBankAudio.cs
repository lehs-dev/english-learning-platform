using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionBankAudio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AudioAssetId",
                schema: "academic",
                table: "TeacherQuestions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeacherQuestions_AudioAssetId",
                schema: "academic",
                table: "TeacherQuestions",
                column: "AudioAssetId");

            migrationBuilder.AddForeignKey(
                name: "FK_TeacherQuestions_MediaAssets_AudioAssetId",
                schema: "academic",
                table: "TeacherQuestions",
                column: "AudioAssetId",
                principalSchema: "content",
                principalTable: "MediaAssets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TeacherQuestions_MediaAssets_AudioAssetId",
                schema: "academic",
                table: "TeacherQuestions");

            migrationBuilder.DropIndex(
                name: "IX_TeacherQuestions_AudioAssetId",
                schema: "academic",
                table: "TeacherQuestions");

            migrationBuilder.DropColumn(
                name: "AudioAssetId",
                schema: "academic",
                table: "TeacherQuestions");
        }
    }
}
