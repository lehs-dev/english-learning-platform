using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVocabularyCollections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.CreateIndex(
                name: "IX_VocabularyCollections_Slug",
                schema: "retention",
                table: "VocabularyCollections",
                column: "Slug",
                unique: true);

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC(N'
                    IF EXISTS (SELECT 1 FROM retention.VocabularyCollections)
                        THROW 51065, ''Downgrade would remove vocabulary collections.'', 1;
                ');
                """);
            migrationBuilder.DropTable(
                name: "VocabularyGroupEntries",
                schema: "retention");

            migrationBuilder.DropTable(
                name: "VocabularyGroups",
                schema: "retention");

            migrationBuilder.DropTable(
                name: "VocabularyCollections",
                schema: "retention");
        }
    }
}
