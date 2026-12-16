namespace EStudy.Application.Identity.TeacherPartnership;

public interface ITeacherActivationGrants
{
    Task<TeacherActivationGrantSnapshot?> FindAsync(
        Guid grantId,
        CancellationToken ct
    );
    Task<TeacherActivationGrantSnapshot?> FindForLearnerAsync(
        Guid grantId,
        Guid learnerId,
        Guid teacherId,
        CancellationToken ct
    );
    Task<TeacherActivationGrantSnapshot?> CurrentForLearnerAsync(
        Guid learnerId,
        Guid teacherId,
        CancellationToken ct
    );
    Task<TeacherActivationGrantSnapshot?> CurrentForTeacherAsync(
        Guid teacherId,
        CancellationToken ct
    );
    Task<bool> RequestConsumedAsync(Guid requestId, CancellationToken ct);
    void Add(TeacherActivationGrantSnapshot grant);
    Task ConsumeAsync(
        Guid grantId,
        Guid requestId,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task RevokeAsync(Guid grantId, DateTimeOffset now, CancellationToken ct);
}
