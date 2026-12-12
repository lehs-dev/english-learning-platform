namespace EStudy.Application.Engagement;

public interface IStudyDayCheckIn
{
    Task<StudyDaySummary> CheckInAsync(
        Guid learnerId,
        DateOnly expectedDate,
        DateTimeOffset at,
        CancellationToken ct
    );
}
