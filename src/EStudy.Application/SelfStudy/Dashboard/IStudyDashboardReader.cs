using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy;

public interface IStudyDashboardReader
{
    Task<StudyDashboardFacts> ReadAsync(Guid learner, CancellationToken ct);
    Task<IReadOnlyList<CoursePlanLesson>> CourseLessonsAsync(
        Guid learner,
        CancellationToken ct
    );
    Task<long> ExperienceAsync(Guid learner, CancellationToken ct);
    Task<(
        StudyActivityDefinition[] Activities,
        StudyCurriculumProgress? Curriculum
    )> CatalogAsync(Guid learner, DateTimeOffset now, CancellationToken ct);
}
