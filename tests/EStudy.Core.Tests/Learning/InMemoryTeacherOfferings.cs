using EStudy.Application.Learning;
using EStudy.Domain.Learning;

namespace EStudy.Core.Tests.Learning;

internal sealed class InMemoryTeacherOfferings(
    TeacherGuidanceTestContext context
) : ITeacherOfferingStore
{
    internal TeacherOffering? Stored { get; set; }
    internal bool InScope { get; set; } = true;
    internal int Adds { get; private set; }

    public Task<bool> VisibleProfileExistsAsync(
        Guid profileId,
        CancellationToken ct
    ) => Task.FromResult(true);

    public Task<GuidedPage<PublicOffering>> ReadPublicPageAsync(
        Guid profileId,
        int page,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<GuidedPage<OfferingView>> ReadOwnPageAsync(
        Guid teacherId,
        int page,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<bool> CanGuideCourseAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    )
    {
        context.Events.Add("course-scope");
        return Task.FromResult(InScope);
    }

    public Task<bool> HasCurrentVersionAsync(
        Guid courseId,
        CancellationToken ct
    ) => Task.FromResult(true);

    public Task<bool> HasVisibleTeacherProfileAsync(
        Guid teacherId,
        CancellationToken ct
    ) => Task.FromResult(true);

    public Task<TeacherOffering?> FindOwnedAsync(
        Guid offeringId,
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    ) => Task.FromResult(Stored);

    public Task<bool> ExistsAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    ) => Task.FromResult(Stored is not null);

    public void Add(TeacherOffering offering)
    {
        Adds++;
        Stored = offering;
    }

    public Task<OfferingView> ReadViewAsync(
        Guid offeringId,
        CancellationToken ct
    )
    {
        var offering = Stored!;
        return Task.FromResult(
            new OfferingView(
                offering.Id,
                offering.CourseId,
                "Course",
                "A1",
                offering.Revision,
                offering.IsOpen,
                offering.Capacity,
                0,
                TeacherGuidanceTestContext.VersionId
            )
        );
    }

    public Task<TeacherOffering?> FindAsync(
        Guid offeringId,
        CancellationToken ct
    ) => throw new NotSupportedException("Replay must not read an offering.");

    public Task<PublicOffering?> FindPublicAsync(
        Guid offeringId,
        CancellationToken ct
    ) => throw new NotSupportedException();

    public Task<string> ReadTeacherNameAsync(
        Guid teacherId,
        CancellationToken ct
    ) => throw new NotSupportedException();
}
