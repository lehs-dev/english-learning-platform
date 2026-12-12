using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;

namespace EStudy.Application.Engagement;

public interface IStudyDayPersistence
{
    Task<StudyDayAccount?> ReadAccountAsync(
        Guid learnerId,
        CancellationToken ct
    );
    Task<Enrollment?> ReadEnrollmentAsync(
        Guid enrollmentId,
        CancellationToken ct
    );
    Task<bool> IsVersionBlockedAsync(Guid versionId, CancellationToken ct);
    StudyDay? FindStagedDay(Guid learnerId, DateTimeOffset at);
    StudyDay? FindStagedPrevious(Guid learnerId, DateTimeOffset at);
    Task<StudyDay?> FindDayAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    );
    Task<StudyDay?> FindPreviousAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    );
    Task<StudyDay?> ReadDayAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    );
    Task<StudyDay?> ReadPreviousAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    );
    Task<StudyDayPreferences> ReadPreferencesAsync(
        Guid learnerId,
        CancellationToken ct
    );
    Task<IReadOnlyList<DateOnly>> ReadQualifiedDatesAsync(
        Guid learnerId,
        DateOnly endDate,
        CancellationToken ct
    );
    void Add(StudyDay day);
    void AddObservation(SessionStudyObservation observation);
    void AddGrant(
        Guid learnerId,
        XpGrant grant,
        Guid sourceId,
        DateTimeOffset at
    );
    Task SaveAsync(CancellationToken ct);
}
