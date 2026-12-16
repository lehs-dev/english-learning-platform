using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Content;

public sealed class CourseScoringService(
    CourseDraftMutationService drafts,
    IPrivilegedContentTransaction security
)
{
    public Task<CourseDto> ConfigureScoringAsync(
        Actor actor,
        Guid id,
        Guid? lessonId,
        Guid expectedAccountId,
        Guid revision,
        decimal? threshold,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current =>
            {
                if (
                    current.Id != expectedAccountId
                    || current.AccountKind != "Teacher"
                    || current.Has(Permissions.AdminAccess)
                    || !current.Has(Permissions.ConfigureScoring)
                )
                    throw new UseCaseException(
                        403,
                        "access.denied",
                        "Current Teacher scoring authority is required."
                    );
                return drafts.EditAuthorizedAsync(
                    current,
                    id,
                    revision,
                    Permissions.ConfigureScoring,
                    course =>
                        course.ConfigurePassThreshold(
                            lessonId,
                            threshold,
                            Guid.NewGuid()
                        ),
                    ct
                );
            },
            ct
        );
}
