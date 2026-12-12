namespace EStudy.Application.Identity;

// Compatibility with pre-governance local fixtures; after initial provisioning
// every Admin read must have current proof and the requested scope.
public interface IGovernedAdminRead
{
    Task<T> ExecuteAsync<T>(
        string permission,
        bool allLearners,
        Func<Task<T>> operation,
        CancellationToken ct
    );
}
