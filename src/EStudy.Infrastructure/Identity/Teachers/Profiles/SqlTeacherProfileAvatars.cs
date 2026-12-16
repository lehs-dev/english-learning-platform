using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Configuration;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using EStudy.Infrastructure.SelfStudy.Profiles;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class SqlTeacherProfileAvatars(
    StudyDbContext db,
    TeacherProfileSql visibility
) : ITeacherProfileAvatars
{
    public Task<byte[]> CreateThumbnailAsync(
        string? mime,
        long? length,
        Stream body,
        CancellationToken ct
    ) => LearnerAvatarStore.ReadAvatarThumbnailAsync(mime, length, body, ct);

    public void Add(Guid avatarId, byte[] bytes) =>
        db.Set<TeacherProfileAvatar>()
            .Add(new() { Id = avatarId, Content = bytes });

    public async Task RemoveUnreferencedAsync(
        Guid avatarId,
        CancellationToken ct
    )
    {
        if (
            !await db.Set<TeacherProfileSnapshot>()
                .AnyAsync(snapshot => snapshot.AvatarId == avatarId, ct)
        )
            await db.Set<TeacherProfileAvatar>()
                .Where(avatar => avatar.Id == avatarId)
                .ExecuteDeleteAsync(ct);
    }

    public Task<byte[]?> ReadAsync(Guid avatarId, CancellationToken ct) =>
        db.Set<TeacherProfileAvatar>()
            .AsNoTracking()
            .Where(avatar => avatar.Id == avatarId)
            .Select(avatar => avatar.Content)
            .SingleOrDefaultAsync(ct);

    public Task<Guid?> ReadApprovedIdAsync(
        TeacherPublicProfile profile,
        CancellationToken ct
    ) =>
        db.Set<TeacherProfileSnapshot>()
            .Where(snapshot =>
                snapshot.Id == profile.ApprovedSnapshotId
                && snapshot.ProfileId == profile.Id
            )
            .Select(snapshot => snapshot.AvatarId)
            .SingleOrDefaultAsync(ct);

    public Task<Guid?> ReadPublicIdAsync(
        Guid profileId,
        CancellationToken ct
    ) =>
        visibility
            .PublicSnapshots.Where(snapshot => snapshot.ProfileId == profileId)
            .Select(snapshot => snapshot.AvatarId)
            .SingleOrDefaultAsync(ct);
}
