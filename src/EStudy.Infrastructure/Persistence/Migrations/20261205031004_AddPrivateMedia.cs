using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPrivateMedia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM content.MediaAssets) OR EXISTS (SELECT 1 FROM content.PrivateMediaPayloads) THROW 51078, 'Downgrade would erase private media history.', 1;");

            migrationBuilder.DropTable(
                name: "PrivateMediaPayloads",
                schema: "content");

            migrationBuilder.DropTable(
                name: "MediaAssets",
                schema: "content");
        }
    }
}
