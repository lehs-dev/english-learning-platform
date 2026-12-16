using EStudy.Domain.Common;

namespace EStudy.Application.SelfStudy;

public static class StudyReviewIdentity
{
    public static string RequestKey(Guid sessionId, string itemId) =>
        StableIdentifier.Create($"review:{sessionId:D}:{itemId}").ToString("N");
}
