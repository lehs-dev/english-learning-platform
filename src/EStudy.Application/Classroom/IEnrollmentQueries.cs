using EStudy.Domain.Classroom;

namespace EStudy.Application.Classroom;

public interface IEnrollmentQueries
{
    Task<AccessPolicy> PolicyAsync(long id, CancellationToken ct);
    Task SetPolicyAsync(
        long id,
        string mode,
        byte[]? hash,
        CancellationToken ct
    );
    Task<List<Admission>> AdmissionsAsync(
        Guid? learner,
        long? id,
        CancellationToken ct
    );
    Task<Admission> RecordAsync(
        long id,
        Guid learner,
        string state,
        DateTime now,
        bool replace,
        CancellationToken ct
    );
    Task<List<TeachingClass>> OwnedAsync(Guid actor, CancellationToken ct);
    Task<List<ClassReview>> ReviewsAsync(CancellationToken ct);
    Task<List<ClassSection>> SectionsAsync(long id, CancellationToken ct);
    Task<List<long>> QuestionsAsync(long id, CancellationToken ct);
    Task MarkAsync(long id, CancellationToken ct);
    Task<List<ClassActivity>> ActivityAsync(
        Guid learner,
        long id,
        CancellationToken ct
    );
    Task<long?> AttemptEnrollmentAsync(
        Guid learner,
        long attempt,
        CancellationToken ct
    );
}
