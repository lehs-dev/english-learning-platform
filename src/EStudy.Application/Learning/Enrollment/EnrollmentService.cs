using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed class EnrollmentService(
    IEnrollmentRepository repository,
    IEnrollmentQueries queries,
    ICourseRepository courses,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    LearnerOnboardingService onboarding,
    ICoursePublications publications,
    CourseVersionAccess access,
    CourseTuitionPolicy? tuition = null
)
{
    private bool TuitionEnabled => tuition?.Enabled ?? true;

    // A new UC-05 enrollment pins the active publication. An existing
    // enrollment still replays after ordinary supersession.
    public async Task<EnrollmentDto> EnrollAsync(
        Actor actor,
        Guid courseVersionId,
        CancellationToken ct,
        Guid? expectedAccountId = null
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (expectedAccountId.HasValue && expectedAccountId != actor.Id)
            throw new UseCaseException(
                409,
                "learning.account_changed",
                "Account changed. Reload before enrolling."
            );
        var version =
            courseVersionId == Guid.Empty
                ? null
                : await courses.FindAsync(courseVersionId, ct);
        if (version is null || version.Status != PublicationStatus.Published)
            throw new UseCaseException(
                404,
                "content.not_found",
                "Course not found."
            );
        try
        {
            return await publications.InTransactionAsync(
                version.CourseId,
                PublicationLock.Shared,
                async () =>
                {
                    await access.RequireAsync(courseVersionId, ct);
                    var enrolled = await repository.FindAsync(
                        actor.Id,
                        courseVersionId,
                        ct
                    );
                    if (enrolled is { Status: not EnrollmentStatus.Withdrawn })
                        return ToDto(enrolled, version);
                    var active = await publications.FindActiveAsync(
                        version.CourseId,
                        ct
                    );
                    if (active?.Window.CourseVersionId != courseVersionId)
                        throw new UseCaseException(
                            404,
                            "content.not_found",
                            "Course not found."
                        );
                    var pinned = await queries.GetForCourseAsync(
                        actor.Id,
                        version.CourseId,
                        ct
                    );
                    if (pinned is not null)
                        return pinned;
                    if (enrolled is not null)
                        throw new UseCaseException(
                            409,
                            "learning.enrollment_withdrawn",
                            "Ghi danh này đã được hủy."
                        );
                    if (TuitionEnabled && version.PriceVnd > 0)
                        throw new UseCaseException(
                            409,
                            "learning.paid_enrollment_unavailable",
                            "Khóa học có phí đang chờ mở đăng ký."
                        );

                    var enrollment = Enrollment.Create(
                        Guid.NewGuid(),
                        actor.Id,
                        courseVersionId,
                        Guid.NewGuid(),
                        clock.GetUtcNow(),
                        EnrollmentSource.SelfEnrollment
                    );
                    repository.Add(enrollment);
                    await unitOfWork.CommitAsync(ct);
                    return ToDto(enrollment, version);
                },
                ct
            );
        }
        catch (UseCaseException ex)
            when (ex.Code == "learning.enrollment_exists")
        {
            await access.RequireAsync(courseVersionId, ct);
            var winner = await repository.FindAsync(
                actor.Id,
                courseVersionId,
                ct
            );
            if (winner is { Status: not EnrollmentStatus.Withdrawn })
                return ToDto(winner, version);
            throw;
        }
    }

    public async Task<IReadOnlyList<EnrollmentDto>> ListAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        return await queries.ListAsync(actor.Id, ct);
    }

    // Lookup is for the physical version pinned by an existing enrollment.
    // Supersession changes catalog visibility, independent from this read.
    public async Task<EnrollmentView> GetForVersionAsync(
        Actor actor,
        Guid courseVersionId,
        CancellationToken ct,
        bool includePinned = false
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var enrollment =
            courseVersionId == Guid.Empty
                ? null
                : await queries.GetForVersionAsync(
                    actor.Id,
                    courseVersionId,
                    ct
                );
        if (
            !includePinned
            || courseVersionId == Guid.Empty
            || enrollment is { Status: not nameof(EnrollmentStatus.Withdrawn) }
        )
            return new(actor.Id, enrollment);
        if (
            await publications.FindCourseIdAsync(courseVersionId, ct)
            is not Guid courseId
        )
            return new(actor.Id, enrollment);
        var active = await publications.FindActiveAsync(courseId, ct);
        if (
            active is null
            || active.IsBlocked
            || active.Window.CourseVersionId != courseVersionId
        )
            return new(actor.Id, enrollment);
        return new(
            actor.Id,
            enrollment,
            await queries.GetForCourseAsync(actor.Id, courseId, ct)
        );
    }

    public async Task<CoursePreview> OutlineAsync(
        Actor actor,
        Guid courseVersionId,
        CancellationToken ct
    )
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        var enrollment = await repository.FindAsync(
            actor.Id,
            courseVersionId,
            ct
        );
        if (
            enrollment is null
            || enrollment.Status == EnrollmentStatus.Withdrawn
        )
            throw CourseVersionAccess.Denied();
        await access.RequireAsync(courseVersionId, ct);
        var outline = await queries.GetOutlineAsync(courseVersionId, ct)
            ?? throw CourseVersionAccess.Denied();
        return TuitionEnabled ? outline : outline with { PriceVnd = 0 };
    }

    private static EnrollmentDto ToDto(
        Enrollment enrollment,
        CourseVersion version
    ) =>
        new(
            enrollment.Id,
            enrollment.CourseVersionId,
            version.CourseId,
            version.Title,
            version.Level.ToString(),
            enrollment.Status.ToString(),
            enrollment.EnrolledAt
        );
}
