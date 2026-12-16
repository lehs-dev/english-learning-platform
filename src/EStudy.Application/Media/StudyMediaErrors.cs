using EStudy.Application.Common;

namespace EStudy.Application.Media;

internal static class StudyMediaErrors
{
    internal static UseCaseException Missing() =>
        new(404, "media.not_found", "Media not available.");

    internal static UseCaseException Stale() =>
        new(409, "media.stale_revision", "Refresh before retrying.");
}
