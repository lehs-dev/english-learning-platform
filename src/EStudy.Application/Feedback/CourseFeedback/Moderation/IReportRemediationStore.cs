using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

public interface IReportRemediationStore
{
    Task<LearningRelationship?> FindRelationshipAsync(
        Guid relationshipId,
        Guid versionId,
        bool forUpdate,
        CancellationToken ct
    );
    Task<TeacherOffering?> FindOfferingAsync(
        LearningRelationship relationship,
        Guid courseId,
        bool forUpdate,
        CancellationToken ct
    );
    Task<TeacherPublicProfile?> FindProfileAsync(
        Guid teacherId,
        bool forUpdate,
        CancellationToken ct
    );
    Task<RemediationAccountSnapshot?> FindActiveTeacherAsync(
        Guid teacherId,
        CancellationToken ct
    );
    Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    );
}
