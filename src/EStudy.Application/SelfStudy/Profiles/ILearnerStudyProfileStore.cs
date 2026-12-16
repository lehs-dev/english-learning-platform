namespace EStudy.Application.SelfStudy.Profiles;

public interface ILearnerStudyProfileStore
{
    Task<LearnerStudyProfile> LoadAsync(Guid learnerId, CancellationToken ct);
    Task StageAsync(
        Guid learnerId,
        LearnerStudyProfile profile,
        CancellationToken ct
    );
}
