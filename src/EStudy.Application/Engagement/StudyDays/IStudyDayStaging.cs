using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public interface IStudyDayStaging
{
    Task<StudyDay> StageDayAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    );
}
