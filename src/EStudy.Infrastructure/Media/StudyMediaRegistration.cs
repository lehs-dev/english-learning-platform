using EStudy.Application.Learning;
using EStudy.Application.Media;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Media;

internal static class StudyMediaRegistration
{
    internal static IServiceCollection AddStudyMedia(
        this IServiceCollection services
    )
    {
        services.AddScoped<IStudyMediaConfiguration, LocalMediaConfiguration>();
        services.AddScoped<IMediaVerifier, LocalMediaVerifier>();
        services.AddScoped<StudyMediaPolicy>();
        services.AddScoped<IMediaUploadStager, BufferedMediaUploadStager>();
        services.AddScoped<IMediaAssetStore, SqlMediaAssetStore>();
        services.AddScoped<IStudyMediaUnitOfWork, SqlStudyMediaUnitOfWork>();
        services.AddScoped<IStudyMediaReadStore, SqlStudyMediaReadStore>();
        services.AddScoped<IMediaSessionIdentity, MediaSessionIdentitySource>();
        services.AddScoped<StudyMediaReadAccess>();
        services.AddScoped<MediaAssetService>();
        services.AddScoped<CourseMediaAuthoringService>();
        services.AddScoped<EditorialMediaService>();
        services.AddScoped<MediaPlaybackSource>();
        services.AddScoped<IVideoSessionQueries>(provider =>
            provider.GetRequiredService<MediaPlaybackSource>()
        );
        services.AddScoped<IVideoPlaybackSource>(provider =>
            provider.GetRequiredService<MediaPlaybackSource>()
        );
        services.AddScoped<VideoPlaybackService>();
        services.AddScoped<SessionMediaService>();
        services.AddScoped<IStudyMedia, StudyMediaService>();
        return services;
    }
}
