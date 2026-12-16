using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

public interface ITeacherProfileQueries
{
    Task<TeacherProfilePage<PublicTeacherProfile>> SearchAsync(
        string? search,
        string? level,
        int page,
        CancellationToken ct
    );
    Task<PublicTeacherProfile?> FindPublicAsync(
        Guid profileId,
        CancellationToken ct
    );
    Task<TeacherProfileSuggestions?> SuggestionsAsync(
        Guid teacherId,
        CancellationToken ct
    );
    Task<TeacherProfilePage<TeacherProfileView>> QueueAsync(
        Guid reviewerId,
        int page,
        CancellationToken ct
    );
    Task<TeacherPublicProfile?> FindReviewableAsync(
        Guid reviewerId,
        Guid profileId,
        bool pendingOnly,
        CancellationToken ct
    );
    Task<bool> IsReviewableAsync(
        Guid reviewerId,
        Guid profileId,
        CancellationToken ct
    );
    Task<TeacherProfileView> ViewAsync(
        TeacherPublicProfile profile,
        CancellationToken ct
    );
}
