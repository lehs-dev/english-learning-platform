using EStudy.Application.Common;

namespace EStudy.Application.SelfStudy;

public interface IStudySessionTransactions
{
    Task<IApplicationTransaction> BeginAsync(
        Guid learnerId,
        CancellationToken ct
    );
}
