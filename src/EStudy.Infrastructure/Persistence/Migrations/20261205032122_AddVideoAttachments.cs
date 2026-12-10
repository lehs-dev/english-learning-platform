using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVideoAttachments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VideoAttachments",
                schema: "content",
                columns: table => new
                {
                    BlockId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CaptionsAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TranscriptAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM content.VideoAttachments) THROW 51079, 'Downgrade would erase pinned video attachments.', 1;");
            migrationBuilder.DropTable(
                name: "VideoAttachments",
                schema: "content");
        }
    }
}
