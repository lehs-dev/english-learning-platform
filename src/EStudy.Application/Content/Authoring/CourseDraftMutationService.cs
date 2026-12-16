using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using static EStudy.Application.Content.CourseAccess;
using static EStudy.Application.Content.CourseMutationErrors;

namespace EStudy.Application.Content;

public sealed class CourseDraftMutationService(
    ICourseRepository repository,
    IUnitOfWork unitOfWork,
    ICourseOrderCommit orderCommit,
    IPrivilegedContentTransaction security
)
{
    public Task<CourseDto> EditAsync(
        Actor actor,
        Guid id,
        Guid revision,
        Action<CourseVersion> change,
        CancellationToken ct,
        bool reorderCommit = false
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current =>
                EditAuthorizedAsync(
                    current,
                    id,
                    revision,
                    Permissions.Create,
                    change,
                    ct,
                    reorderCommit
                ),
            ct
        );

    internal async Task<CourseDto> EditAuthorizedAsync(
        Actor author,
        Guid id,
        Guid revision,
        string permission,
        Action<CourseVersion> change,
        CancellationToken ct,
        bool reorderCommit = false,
        bool validateMedia = false
    )
    {
        Require(author, permission);
        var course = await ForAuthorAsync(repository, author, id, revision, ct);
        if (validateMedia)
            await repository.RequireReadyMediaAsync(course, ct);

        ApplyChange(() =>
        {
            change(course);
            course.RecordContribution(author.Id);
        });
        if (reorderCommit)
            await orderCommit.CommitReorderAsync(id, ct);
        else
            await unitOfWork.CommitAsync(ct);
        return CourseProjection.ToDto(course);
    }
}
