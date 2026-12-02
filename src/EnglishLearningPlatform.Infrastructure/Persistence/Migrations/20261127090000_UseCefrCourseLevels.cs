using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EnglishLearningPlatform.Infrastructure.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261127090000_UseCefrCourseLevels")]
public sealed class UseCefrCourseLevels : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [Courses]
            SET [Level] = CASE [Level]
                WHEN N'Beginner' THEN N'A1'
                WHEN N'Elementary' THEN N'A2'
                WHEN N'Intermediate' THEN N'B1'
                WHEN N'UpperIntermediate' THEN N'B2'
                WHEN N'Advanced' THEN N'C1'
            END
            WHERE [Level] IN (N'Beginner', N'Elementary', N'Intermediate', N'UpperIntermediate', N'Advanced');
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [Courses]
            SET [Level] = CASE [Level]
                WHEN N'A1' THEN N'Beginner'
                WHEN N'A2' THEN N'Elementary'
                WHEN N'B1' THEN N'Intermediate'
                WHEN N'B2' THEN N'UpperIntermediate'
                WHEN N'C1' THEN N'Advanced'
                WHEN N'C2' THEN N'Advanced'
            END
            WHERE [Level] IN (N'A1', N'A2', N'B1', N'B2', N'C1', N'C2');
            """);
    }
}
