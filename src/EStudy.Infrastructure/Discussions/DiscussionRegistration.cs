using EStudy.Application.Discussions;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Discussions;

internal static class DiscussionRegistration
{
    internal static IServiceCollection AddDiscussions(
        this IServiceCollection services
    )
    {
        services.AddScoped<IDiscussionAccessStore, SqlDiscussionAccessStore>();
        services.AddScoped<
            IDiscussionCommentStore,
            SqlDiscussionCommentStore
        >();
        services.AddScoped<IDiscussionReportStore, SqlDiscussionReportStore>();
        services.AddScoped<IDiscussionReadStore, SqlDiscussionReadStore>();
        services.AddScoped<IDiscussionUnitOfWork, SqlDiscussionUnitOfWork>();
        services.AddScoped<DiscussionAccessService>();
        services.AddScoped<
            IDiscussionCommentCommands,
            DiscussionCommentService
        >();
        services.AddScoped<
            IDiscussionReportCommands,
            DiscussionReportService
        >();
        services.AddScoped<IDiscussionQueries, DiscussionQueryService>();
        return services;
    }
}
