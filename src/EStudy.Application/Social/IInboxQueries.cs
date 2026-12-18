using EStudy.Domain.Identity.Profiles;
using EStudy.Domain.Social;

namespace EStudy.Application.Social;

public interface IInboxQueries
{
    Task<AccountProfile?> PersonAsync(
        Guid actor,
        string term,
        CancellationToken ct
    );
    Task<List<InboxEvent>> EventsAsync(
        Guid actor,
        long after,
        bool notices,
        CancellationToken ct
    );
    Task ReadAsync(Guid actor, long id, CancellationToken ct);
    Task<long> LastAsync(Guid actor, CancellationToken ct);
    Task<List<DirectMessage>> MessagesAsync(
        Guid actor,
        Guid peer,
        CancellationToken ct
    );
}
