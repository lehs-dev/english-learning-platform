using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

using static TeacherProfileErrors;

public sealed class TeacherProfileDirectoryService(
    ITeacherProfileQueries queries,
    ITeacherProfileUnitOfWork unitOfWork
)
{
    public async Task<TeacherProfilePage<PublicTeacherProfile>> SearchAsync(
        string? search,
        string? level,
        int page,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var result = await queries.SearchAsync(search, level, page, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<PublicTeacherProfile> PublicAsync(
        Guid id,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var result = await queries.FindPublicAsync(id, ct) ?? throw Missing();
        await tx.CommitAsync(ct);
        return result;
    }
}
