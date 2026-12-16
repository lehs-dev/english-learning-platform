using EStudy.Application.Common;

namespace EStudy.Application.SelfStudy.Profiles;

public interface ILearnerStudyPreferencePersistence
{
    Task<IApplicationTransaction> BeginAsync(
        Guid learnerId,
        CancellationToken ct
    );
    Task UpdateDisplayNameAsync(
        Guid learnerId,
        string displayName,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<bool> TrySavePreferencesAsync(
        Guid learnerId,
        DateTimeOffset now,
        bool minutesChanged,
        bool creatingLearningProfile,
        CancellationToken ct
    );
    Task SaveAttendanceAsync(CancellationToken ct);
}
