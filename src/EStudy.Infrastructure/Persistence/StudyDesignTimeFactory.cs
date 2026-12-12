using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EStudy.Infrastructure.Persistence;

public sealed class StudyDesignTimeFactory
    : IDesignTimeDbContextFactory<StudyDbContext>
{
    public StudyDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable(
            "ConnectionStrings__StudyDb"
        )
            ?? "Server=localhost,1433;Database=EStudy;User Id=sa;Password=REPLACE_VIA_ENV;Encrypt=True;TrustServerCertificate=True";
        return new StudyDbContext(
            new DbContextOptionsBuilder<StudyDbContext>()
                .UseSqlServer(connection)
                .Options
        );
    }
}
