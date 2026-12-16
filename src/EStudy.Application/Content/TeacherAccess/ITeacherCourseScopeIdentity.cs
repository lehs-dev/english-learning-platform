using EStudy.Application.Identity;

namespace EStudy.Application.Content;

public interface ITeacherCourseScopeIdentity : ITeacherSessionIdentity
{
    Task<bool> IsLinkedTeacherAsync(
        Guid learnerId,
        Guid teacherId,
        CancellationToken ct
    );
    Task<bool> HasTeacherAccountLinkAsync(Guid teacherId, CancellationToken ct);
    Task<IReadOnlySet<string>> ReadPermissionsAsync(
        Guid teacherId,
        CancellationToken ct
    );
}
