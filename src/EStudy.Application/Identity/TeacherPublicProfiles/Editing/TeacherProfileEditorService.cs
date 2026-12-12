using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

using static TeacherProfileErrors;

public sealed class TeacherProfileEditorService(
    ITeacherProfileRepository profiles,
    ITeacherProfileQueries queries,
    ITeacherProfileUnitOfWork unitOfWork,
    TeacherProfileAccess access,
    TimeProvider clock
)
{
    public async Task<TeacherProfileView?> OwnAsync(CancellationToken ct)
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var id = await access.RequireTeacherAsync(ct);
        var profile = await profiles.FindOwnAsync(id, false, ct);
        var result = profile is null
            ? null
            : await queries.ViewAsync(profile, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<TeacherProfileSuggestions?> SuggestionsAsync(
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var teacherId = await access.RequireTeacherAsync(ct);
        var result = await queries.SuggestionsAsync(teacherId, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<TeacherProfileView> EditAsync(
        TeacherProfileEdit input,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var teacherId = await access.RequireTeacherAsync(ct);
        Expect(teacherId, input.ExpectedAccountId);
        var profile = await profiles.FindOwnAsync(teacherId, true, ct);
        if ((profile is null) != (input.ExpectedRevision is null))
            throw Conflict();
        if (profile is null)
        {
            profile = new(Guid.NewGuid(), teacherId, Guid.NewGuid());
            profiles.Add(profile);
        }
        Change(() =>
            profile.Edit(
                input.ExpectedRevision ?? profile.Revision,
                Guid.NewGuid(),
                input.DisplayName,
                input.Introduction,
                input.Specialties,
                input.Experience,
                input.Levels,
                input.Qualifications
            )
        );
        unitOfWork.AddAudit(
            teacherId,
            "teachers.profile.edit",
            profile,
            clock.GetUtcNow()
        );
        if (!await unitOfWork.TrySaveAsync(ct))
            throw Conflict();
        var result = await queries.ViewAsync(profile, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public Task<TeacherProfileView> SubmitAsync(
        TeacherProfileCommand input,
        CancellationToken ct
    ) => OwnChangeAsync(input, false, ct);

    public Task<TeacherProfileView> HideAsync(
        TeacherProfileCommand input,
        CancellationToken ct
    ) => OwnChangeAsync(input, true, ct);

    private async Task<TeacherProfileView> OwnChangeAsync(
        TeacherProfileCommand input,
        bool hide,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var teacherId = await access.RequireTeacherAsync(ct);
        Expect(teacherId, input.ExpectedAccountId);
        var profile = await profiles.FindOwnAsync(teacherId, true, ct)
            ?? throw Missing();
        Change(() =>
        {
            if (hide)
                profile.Hide(input.ExpectedRevision, Guid.NewGuid());
            else
                profile.Submit(
                    input.ExpectedRevision,
                    Guid.NewGuid(),
                    clock.GetUtcNow()
                );
        });
        unitOfWork.AddAudit(
            teacherId,
            hide ? "teachers.profile.hide" : "teachers.profile.submit",
            profile,
            clock.GetUtcNow()
        );
        if (!await unitOfWork.TrySaveAsync(ct))
            throw Conflict();
        var result = await queries.ViewAsync(profile, ct);
        await tx.CommitAsync(ct);
        return result;
    }
}
