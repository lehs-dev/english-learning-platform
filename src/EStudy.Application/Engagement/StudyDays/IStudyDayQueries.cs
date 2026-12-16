namespace EStudy.Application.Engagement;

public interface IStudyDayQueries
{
    Task<StudyDaySummary> CurrentAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    );
}
