using EStudy.Application.Common;
using EStudy.Domain.Engagement;

namespace EStudy.Application.Learning;

internal static class CourseSessionCommandPolicy
{
    internal static ObservedStudyInterval? ObservedBetween(
        DateTimeOffset lastActivity,
        DateTimeOffset now
    ) =>
        now > lastActivity
            ? ObservedStudyInterval.Between(lastActivity, now)
            : null;

    internal static string ValidateLearningCommand(
        Guid revision,
        string requestKey
    )
    {
        if (revision == Guid.Empty)
            throw new UseCaseException(
                400,
                "learning.invalid_revision",
                "Session revision is required."
            );
        return RequireRequestKey(requestKey);
    }

    internal static string RequireRequestKey(string requestKey)
    {
        var key = requestKey?.Trim();
        if (string.IsNullOrEmpty(key) || key.Length > 64)
            throw new UseCaseException(
                400,
                "learning.invalid_request_key",
                "A request key is required."
            );
        return key;
    }
}
