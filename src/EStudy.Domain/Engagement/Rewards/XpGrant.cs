using EStudy.Domain.Common;
using EStudy.Domain.Retention;

namespace EStudy.Domain.Engagement;

// BR-038 and P-04. Only a finalized server fact is eligible for a grant.
public sealed record XpGrant
{
    private XpGrant(XpGrantKind kind, string sourceKey, int delta)
    {
        Kind = kind;
        SourceKey = sourceKey;
        Delta = delta;
    }

    public XpGrantKind Kind { get; }
    public string SourceKey { get; }
    public int Delta { get; }

    public static XpGrant LessonCompleted(Guid logicalLessonId) =>
        new(
            XpGrantKind.LessonCompleted,
            $"lesson-complete:{RequireId(logicalLessonId):D}",
            XpPoints.Lesson
        );

    public static XpGrant? LessonPerfect(
        Guid logicalLessonId,
        bool eligiblePerfect
    )
    {
        RequireId(logicalLessonId);
        return eligiblePerfect
            ? new(
                XpGrantKind.LessonPerfect,
                $"lesson-perfect:{logicalLessonId:D}",
                XpPoints.Perfect
            )
            : null;
    }

    public static XpGrant? Review(
        Guid reviewLogId,
        DateTimeOffset previousDueAt,
        DateTimeOffset reviewedAt,
        RecallRating rating
    )
    {
        RequireId(reviewLogId);
        if (!Enum.IsDefined(rating))
            throw new DomainException(
                "engagement.invalid_rating",
                "Invalid recall rating."
            );
        return reviewedAt >= previousDueAt && rating != RecallRating.Again
            ? new(
                XpGrantKind.DueReview,
                $"srs-due:{reviewLogId:D}",
                XpPoints.DueReview
            )
            : null;
    }

    public static XpGrant SectionCompleted(Guid logicalSectionId) =>
        new(
            XpGrantKind.SectionCompleted,
            $"section-complete:{RequireId(logicalSectionId):D}",
            XpPoints.Section
        );

    public static XpGrant SelfStudyCompleted(string completionKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(completionKey);
        var hash = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(completionKey)
        );
        return new(
            XpGrantKind.SelfStudyCompleted,
            "self:" + Convert.ToHexString(hash),
            XpPoints.Lesson
        );
    }

    public static XpGrant SelfStudyReview(Guid sessionId, string wordId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(wordId);
        var hash = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(
                $"{RequireId(sessionId):D}:{wordId}"
            )
        );
        return new(
            XpGrantKind.SelfStudyReview,
            "self-review:" + Convert.ToHexString(hash),
            XpPoints.DueReview
        );
    }

    public static XpGrant DailyGoal(Guid studyDayId) =>
        new(
            XpGrantKind.DailyGoal,
            $"daily-goal:{RequireId(studyDayId):D}",
            DailyXpPolicy.Points
        );

    private static Guid RequireId(Guid id) =>
        id != Guid.Empty
            ? id
            : throw new DomainException(
                "engagement.invalid_identity",
                "Stable source identity is required."
            );
}
