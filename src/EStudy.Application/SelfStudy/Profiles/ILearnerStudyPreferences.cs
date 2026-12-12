namespace EStudy.Application.SelfStudy.Profiles;

public interface ILearnerStudyPreferences
{
    Task SavePreferencesAsync(
        Guid learner,
        StudyPreferences input,
        CancellationToken ct
    );
}
