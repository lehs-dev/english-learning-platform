using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EStudy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTeacherGuidance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_Enrollments_Id_UserId_CourseVersionId",
                schema: "learning",
                table: "Enrollments",
                columns: new[] { "Id", "UserId", "CourseVersionId" });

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
                    table.CheckConstraint("CK_LearningRelationships_Consent", "[TeacherId]<>[LearnerId] AND [SharingPolicyVersion]='guided/1' AND [ConsentedAt]=[ActivatedAt] AND [TeacherEpochAtActivation]>=0 AND [LearnerEpochAtActivation]>=0 AND LEN([Alias]) BETWEEN 1 AND 80");
                    table.CheckConstraint("CK_LearningRelationships_End", "([EndedAt] IS NULL AND [EndedBy] IS NULL AND [EndReason] IS NULL AND [EndKind] IS NULL) OR ([EndedAt]>=[ActivatedAt] AND (([EndKind]='Revoked' AND [EndedBy] IS NULL AND [EndReason] IS NOT NULL) OR ([EndKind]='LearnerEnded' AND [EndedBy]=[LearnerId]) OR ([EndKind]='TeacherEnded' AND [EndedBy]=[TeacherId] AND [EndReason] IS NOT NULL)))");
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
                        name: "FK_LearningRelationships_TeacherOfferings_OfferingId_TeacherId",
                        columns: x => new { x.OfferingId, x.TeacherId },
                        principalSchema: "learning",
                        principalTable: "TeacherOfferings",
                        principalColumns: new[] { "Id", "TeacherId" },
                        onDelete: ReferentialAction.Restrict);
                });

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
                name: "IX_TeacherOfferings_TeacherId_CourseId",
                schema: "learning",
                table: "TeacherOfferings",
                columns: new[] { "TeacherId", "CourseId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [learning].[LearningRelationships]) OR EXISTS (SELECT 1 FROM [learning].[TeacherOfferings]) THROW 51089, 'Teacher guidance history exists; use roll-forward remediation.', 1;");
            migrationBuilder.DropTable(
                name: "LearningRelationships",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "TeacherOfferings",
                schema: "learning");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Enrollments_Id_UserId_CourseVersionId",
                schema: "learning",
                table: "Enrollments");
        }
    }
}
