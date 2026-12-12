using EStudy.Application.Identity;

namespace EStudy.Application.Content;

// The implementation binds server session, re-reads current grants and owns
// the shared transaction before any privileged content operation runs.
public interface IPrivilegedContentTransaction
{
    Task<T> ExecuteAsync<T>(
        Actor actor,
        string permission,
        Func<Actor, Task<T>> operation,
        CancellationToken ct
    );
}
