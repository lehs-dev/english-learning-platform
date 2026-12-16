using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

using static TeacherProfileErrors;

public sealed class TeacherProfileAvatarService(
    ITeacherProfileRepository profiles,
    ITeacherProfileQueries queries,
    ITeacherProfileAvatars avatars,
    ITeacherProfileUnitOfWork unitOfWork,
    TeacherProfileAccess access,
    TimeProvider clock
)
{
    public async Task<TeacherProfileView> ChangeAvatarAsync(
        TeacherProfileCommand input,
        Stream? body,
        string? mime,
        long? length,
        CancellationToken ct
    )
    {
        Expect(await access.RequireTeacherAsync(ct), input.ExpectedAccountId);
        var thumbnail = body is null
            ? null
            : await avatars.CreateThumbnailAsync(mime, length, body, ct);
        await using var tx = await unitOfWork.BeginAsync(ct);
        var teacherId = await access.RequireTeacherAsync(ct);
        Expect(teacherId, input.ExpectedAccountId);
        var profile = await profiles.FindOwnAsync(teacherId, true, ct)
            ?? throw Missing();
        var former = profile.AvatarId;
        Guid? avatarId = thumbnail is null ? null : Guid.NewGuid();
        Change(() =>
            profile.ChangeAvatar(
                input.ExpectedRevision,
                Guid.NewGuid(),
                avatarId
            )
        );
        if (avatarId is Guid created)
            avatars.Add(created, thumbnail!);
        unitOfWork.AddAudit(
            teacherId,
            avatarId is null
                ? "teachers.profile.avatar_remove"
                : "teachers.profile.avatar_upload",
            profile,
            clock.GetUtcNow()
        );
        if (!await unitOfWork.TrySaveAsync(ct))
            throw Conflict();
        if (former is Guid formerId)
            await avatars.RemoveUnreferencedAsync(formerId, ct);
        var result = await queries.ViewAsync(profile, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<byte[]> OwnAvatarAsync(
        bool approved,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var teacherId = await access.RequireTeacherAsync(ct);
        var profile = await profiles.FindOwnAsync(teacherId, false, ct)
            ?? throw Missing();
        var result = await ProfileAvatarAsync(profile, approved, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<byte[]> ReviewAvatarAsync(
        Guid id,
        bool approved,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var reviewerId = await access.RequireReviewerAsync(false, ct);
        var profile = await queries.FindReviewableAsync(
            reviewerId,
            id,
            true,
            ct
        ) ?? throw Missing();
        var result = await ProfileAvatarAsync(profile, approved, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<byte[]> PublicAvatarAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var avatarId = await avatars.ReadPublicIdAsync(id, ct);
        var result = await AvatarAsync(avatarId, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    private async Task<byte[]> ProfileAvatarAsync(
        TeacherPublicProfile profile,
        bool approved,
        CancellationToken ct
    )
    {
        var avatarId = approved
            ? await avatars.ReadApprovedIdAsync(profile, ct)
            : profile.AvatarId;
        return await AvatarAsync(avatarId, ct);
    }

    private async Task<byte[]> AvatarAsync(Guid? id, CancellationToken ct) =>
        id is null
            ? throw Missing()
            : await avatars.ReadAsync(id.Value, ct) ?? throw Missing();
}
