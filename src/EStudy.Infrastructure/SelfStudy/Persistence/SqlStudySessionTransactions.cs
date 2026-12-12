using EStudy.Application.Common;
using EStudy.Application.SelfStudy;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using static EStudy.Infrastructure.SelfStudy.Persistence.StudySessionStorage;

namespace EStudy.Infrastructure.SelfStudy.Persistence;

internal sealed class SqlStudySessionTransactions(StudyDbContext db)
    : IStudySessionTransactions
{
    public async Task<IApplicationTransaction> BeginAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await db.BeginLearnerUpdateAsync(learnerId, ct)
        );
}
