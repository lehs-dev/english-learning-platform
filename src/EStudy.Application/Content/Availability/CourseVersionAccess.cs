using EStudy.Application.Common;

namespace EStudy.Application.Content;

public sealed class CourseVersionAccess(ICourseVersionAccess access)
{
    public async Task RequireAsync(Guid versionId, CancellationToken ct)
    {
        if (await access.IsBlockedAsync(versionId, ct))
            throw Denied();
    }

    public Task<bool> IsBlockedAsync(Guid versionId, CancellationToken ct) =>
        access.IsBlockedAsync(versionId, ct);

    public static UseCaseException Denied() =>
        new(404, "content.not_found", "Nội dung học hiện không truy cập được.");
}
