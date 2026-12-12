using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public interface ITeacherOfferingStore
{
    Task<bool> VisibleProfileExistsAsync(Guid profileId, CancellationToken ct);
    Task<GuidedPage<PublicOffering>> ReadPublicPageAsync(
        Guid profileId,
        int page,
        CancellationToken ct
    );
    Task<GuidedPage<OfferingView>> ReadOwnPageAsync(
        Guid teacherId,
        int page,
        CancellationToken ct
    );
    Task<bool> CanGuideCourseAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    );
    Task<bool> HasCurrentVersionAsync(Guid courseId, CancellationToken ct);
    Task<bool> HasVisibleTeacherProfileAsync(
        Guid teacherId,
        CancellationToken ct
    );
    Task<TeacherOffering?> FindOwnedAsync(
        Guid offeringId,
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    );
    Task<bool> ExistsAsync(Guid teacherId, Guid courseId, CancellationToken ct);
    void Add(TeacherOffering offering);
    Task<OfferingView> ReadViewAsync(Guid offeringId, CancellationToken ct);
    Task<TeacherOffering?> FindAsync(Guid offeringId, CancellationToken ct);
    Task<PublicOffering?> FindPublicAsync(
        Guid offeringId,
        CancellationToken ct
    );
    Task<string> ReadTeacherNameAsync(Guid teacherId, CancellationToken ct);
}
