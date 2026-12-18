using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace EStudy.Infrastructure.Persistence.Platform;

internal sealed class PlatformModelKey : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime) =>
        (
            context.GetType(),
            ((PlatformDbContext)context).WithLearningSetup,
            designTime
        );
}
