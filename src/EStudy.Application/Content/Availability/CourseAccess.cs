using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

internal static class CourseAccess
{
    public static void Require(Actor actor, string permission)
    {
        if (!actor.Has(permission))
            throw new UseCaseException(
                403,
                "access.denied",
                "Permission denied."
            );
    }

    public static void RequireAdmin(Actor actor, string permission)
    {
        Require(actor, Permissions.AdminAccess);
        Require(actor, permission);
    }

    public static async Task<CourseVersion> ForAuthorAsync(
        ICourseRepository repository,
        Actor author,
        Guid id,
        Guid expectedRevision,
        CancellationToken ct
    )
    {
        var course = await repository.FindAsync(id, ct);
        if (
            course is null
            || !await repository.CanAuthorAsync(course, author, ct)
        )
            throw new UseCaseException(
                404,
                "content.not_found",
                "Course not found."
            );
        RequireCurrentRevision(course, expectedRevision);
        return course;
    }

    public static void RequireCurrentRevision(
        CourseVersion course,
        Guid expectedRevision
    )
    {
        if (course.Revision != expectedRevision)
            throw new UseCaseException(
                409,
                "content.stale_revision",
                "Refresh the course and retry."
            );
    }

    public static async Task RequireLinkedIndependenceAsync(
        ICourseRepository repository,
        CourseVersion course,
        Guid actorId,
        string code,
        CancellationToken ct
    )
    {
        var linked = await repository.FindLinkedAccountAsync(actorId, ct);
        if (linked.HasValue && !course.IsIndependent(linked.Value))
            throw new UseCaseException(
                409,
                code,
                "Linked contributors cannot decide or publish this content."
            );
    }
}
