using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity.Profiles;
using EStudy.Domain.Identity.Profiles;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Profiles;

internal sealed class ManagementQueries(PlatformDbContext db)
    : IManagementQueries
{
    public Task<List<AccountProfile>> AccountsAsync(CancellationToken ct) =>
        db.Set<AccountProfile>()
            .AsNoTracking()
            .OrderBy(x => x.Handle)
            .ToListAsync(ct);

    public Task<List<AuditEvent>> AuditAsync(CancellationToken ct) =>
        db.Set<AuditEvent>()
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .ToListAsync(ct);

    public Task<List<TeacherProfile>> TeachersAsync(CancellationToken ct) =>
        db.Set<TeacherProfile>()
            .AsNoTracking()
            .OrderBy(x => x.UserId)
            .ToListAsync(ct);

    public Task<LearningTotals> MetricsAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<LearningTotals>(
                $"""
SELECT (SELECT COUNT(DISTINCT LearnerId) FROM study.Attempts WHERE UpdatedAt>=DATEADD(hour,-7,CONVERT(datetime2,{from})) AND UpdatedAt<DATEADD(hour,-7,CONVERT(datetime2,{to}))) ActiveLearners,
(SELECT COUNT(*) FROM study.vStudyCompletions WHERE EndedAt>=DATEADD(hour,-7,CONVERT(datetime2,{from})) AND EndedAt<DATEADD(hour,-7,CONVERT(datetime2,{to}))) CompletedSelfStudyLessons,
(SELECT COUNT(*) FROM study.Attempts WHERE ClassId IS NOT NULL AND State='Completed' AND EndedAt>=DATEADD(hour,-7,CONVERT(datetime2,{from})) AND EndedAt<DATEADD(hour,-7,CONVERT(datetime2,{to}))) CompletedClassLessons,
(SELECT COUNT(*) FROM study.StudyDays WHERE CheckedInAt IS NOT NULL AND StudyDate>={from} AND StudyDate<{to}) CheckIns
"""
            )
            .SingleAsync(ct);

    private sealed record GroupRow(
        long Id,
        string Name,
        string Codes,
        byte[] Stamp
    );

    public async Task<List<WorkGroup>> GroupsAsync(CancellationToken ct) =>
        (
            await db
                .Database.SqlQueryRaw<GroupRow>(
                    "SELECT Id,Name,Codes,Stamp FROM app.WorkGroups ORDER BY Id"
                )
                .ToListAsync(ct)
        )
            .Select(x => new WorkGroup(
                x.Id,
                x.Name,
                JsonSerializer.Deserialize<string[]>(x.Codes)!,
                x.Stamp
            ))
            .ToList();

    public Task<long[]> MembershipsAsync(Guid id, CancellationToken ct) =>
        db
            .Database.SqlQuery<long>(
                $"SELECT GroupId AS [Value] FROM app.AdminGroups WHERE UserId={id} ORDER BY GroupId"
            )
            .ToArrayAsync(ct);

    public Task<string[]> CodesAsync(CancellationToken ct) =>
        db
            .Database.SqlQueryRaw<string>(
                "SELECT DISTINCT ClaimValue AS [Value] FROM dbo.AspNetRoleClaims rc JOIN dbo.AspNetRoles r ON r.Id=rc.RoleId WHERE r.Name='Admin' AND ClaimType='permission' ORDER BY ClaimValue"
            )
            .ToArrayAsync(ct);

    public async Task<long> SaveGroupAsync(
        long? id,
        string name,
        string[] permissions,
        byte[]? expected,
        CancellationToken ct
    )
    {
        var json = JsonSerializer.Serialize(permissions);
        if (id == null)
            return (
                await db
                    .Database.SqlQuery<long>(
                        $"INSERT app.WorkGroups(Name,Codes) OUTPUT inserted.Id AS [Value] VALUES({name},{json})"
                    )
                    .ToListAsync(ct)
            ).Single();
        if (
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE app.WorkGroups SET Name={name},Codes={json} WHERE Id={id} AND Stamp={expected}",
                ct
            ) != 1
        )
            throw new UseCaseException(
                409,
                "resource.changed",
                "Refresh the group."
            );
        return id.Value;
    }

    public async Task AssignAsync(Guid id, long[] groups, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE app.AdminGroups WHERE UserId={id}; UPDATE app.Profiles SET DisplayName=DisplayName WHERE UserId={id}",
            ct
        );
        foreach (var group in groups)
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT app.AdminGroups(UserId,GroupId) VALUES({id},{group})",
                ct
            );
    }

    public Task<long[]> CredentialsAsync(Guid id, CancellationToken ct) =>
        db
            .Database.SqlQuery<long>(
                $"SELECT AssetId AS [Value] FROM app.Credentials WHERE UserId={id} ORDER BY AssetId"
            )
            .ToArrayAsync(ct);

    public async Task BindAsync(Guid id, long[] assets, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE app.Credentials WHERE UserId={id}",
            ct
        );
        foreach (var asset in assets)
            if (
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT app.Credentials(UserId,AssetId) SELECT UploadedBy,Id FROM catalog.Assets WITH(HOLDLOCK) WHERE Id={asset} AND UploadedBy={id} AND Kind='Image' AND State='Ready' AND Location LIKE 'Credential/%'",
                    ct
                ) != 1
            )
                throw new UseCaseException(
                    422,
                    "studio.invalid_asset",
                    "Invalid credential."
                );
    }
}
