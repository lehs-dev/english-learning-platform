using EStudy.Application.Identity;

namespace EStudy.Application.Analytics.Teaching;

public interface ITeacherReportingQueries
{
    Task<object> TeacherDashboardAsync(Actor actor, CancellationToken ct);
    Task<object> TeacherReportAsync(
        Actor actor,
        DateOnly? start,
        DateOnly? end,
        Guid? courseVersionId,
        Guid? lessonId,
        string? courseStatus,
        CancellationToken ct
    );
}
