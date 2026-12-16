using EStudy.Domain.Content;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Analytics.Administration;

internal sealed class AdminCourseRow
{
    public Guid Id { get; init; }
    public Guid CourseId { get; init; }
    public Guid AuthorId { get; init; }
    public int Number { get; init; }
    public string Title { get; init; } = "";
    public string? Author { get; init; }
    public ProficiencyLevel Level { get; init; }
    public DateTimeOffset? RecordedAt { get; init; }
    public string DateKind { get; init; } = "";
    public string Status { get; init; } = "";

    internal static IQueryable<AdminCourseRow> Query(StudyDbContext db) =>
        from course in db.CourseVersions.AsNoTracking()
        let active = db.Set<PublicationWindow>()
            .Any(window =>
                window.CourseVersionId == course.Id && window.EndedAt == null
            )
        let blocked = db.Set<CourseVersionAccessBlock>()
            .Any(block => block.CourseVersionId == course.Id)
        let submittedAt = course.ReviewRequests.Min(round =>
            (DateTimeOffset?)round.SubmittedAt
        )
        select new AdminCourseRow
        {
            Id = course.Id,
            CourseId = course.CourseId,
            Title = course.Title,
            Number = course.Number,
            AuthorId = course.AuthorId,
            Level = course.Level,
            Author = db
                .AccountStates.Where(row => row.UserId == course.AuthorId)
                .Select(row => row.DisplayName)
                .FirstOrDefault(),
            RecordedAt = course.CreatedAt ?? submittedAt ?? course.PublishedAt,
            DateKind =
                course.CreatedAt.HasValue ? "Created"
                : submittedAt.HasValue ? "Submitted"
                : course.PublishedAt.HasValue ? "Published"
                : "Unknown",
            Status =
                blocked ? "Hidden"
                : course.ArchivedAt.HasValue ? "Archived"
                : course.Status == PublicationStatus.Published && !active
                    ? "Superseded"
                : course.Status.ToString(),
        };
}
