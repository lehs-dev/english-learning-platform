using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

public interface ITeacherProfileRepository
{
    Task<TeacherPublicProfile?> FindOwnAsync(
        Guid teacherId,
        bool forUpdate,
        CancellationToken ct
    );
    Task<TeacherPublicProfile> LoadAsync(
        Guid profileId,
        bool forUpdate,
        CancellationToken ct
    );
    void Add(TeacherPublicProfile profile);
    void AddDecisionSnapshot(
        TeacherPublicProfile profile,
        TeacherProfileSnapshot snapshot,
        Guid expectedRevision
    );
}
