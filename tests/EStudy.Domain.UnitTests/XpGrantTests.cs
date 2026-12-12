using EStudy.Domain.Common;
using EStudy.Domain.Engagement;
using EStudy.Domain.Retention;

namespace EStudy.Domain.UnitTests;

public sealed class XpGrantTests
{
    [Fact]
    public void CompletionAndPerfectUseSeparateKeysForTheLogicalLesson()
    {
        var lesson = Guid.NewGuid();
        var completed = XpGrant.LessonCompleted(lesson);
        var perfect = Assert.IsType<XpGrant>(XpGrant.LessonPerfect(lesson, true));

        Assert.Equal(($"lesson-complete:{lesson:D}", 20), (completed.SourceKey, completed.Delta));
        Assert.Equal(($"lesson-perfect:{lesson:D}", 10), (perfect.SourceKey, perfect.Delta));
        Assert.Null(XpGrant.LessonPerfect(lesson, false));
        Assert.Equal(completed, XpGrant.LessonCompleted(lesson));
        Assert.NotEqual(completed.SourceKey, XpGrant.LessonCompleted(Guid.NewGuid()).SourceKey);
        Assert.Throws<DomainException>(() => XpGrant.LessonCompleted(Guid.Empty));
    }

    [Fact]
    public void StableSectionHasItsOwnFirstCompletionKey()
    {
        var id = Guid.NewGuid();
        var grant = XpGrant.SectionCompleted(id);
        Assert.Equal(XpGrantKind.SectionCompleted, grant.Kind);
        Assert.Equal(50, grant.Delta);
        Assert.Equal($"section-complete:{id:D}", grant.SourceKey);
        Assert.NotEqual(XpGrant.LessonCompleted(id).SourceKey, grant.SourceKey);
        Assert.Throws<DomainException>(() => XpGrant.SectionCompleted(Guid.Empty));
    }

    [Theory]
    [InlineData(XpGrantKind.LessonCompleted, 20)]
    [InlineData(XpGrantKind.LessonPerfect, 10)]
    [InlineData(XpGrantKind.DueReview, 2)]
    [InlineData(XpGrantKind.DailyGoal, 15)]
    [InlineData(XpGrantKind.SectionCompleted, 50)]
    public void ReversalIsExactAndRequiresOriginalAndReason(XpGrantKind kind, int amount)
    {
        var original = Guid.NewGuid();
        var actor = Guid.NewGuid();
        var key = Guid.NewGuid();
        var reversal = XpReversal.Create(original, kind, amount, actor, key, " reviewed evidence ");
        Assert.Equal(-amount, reversal.Delta);
        Assert.Equal($"xp-reversal:{original:D}", reversal.SourceKey);
        Assert.Equal("reviewed evidence", reversal.Reason);
        Assert.Throws<DomainException>(() => XpReversal.Create(original, kind, amount + 1, actor, key, "reason"));
        Assert.Throws<DomainException>(() => XpReversal.Create(original, kind, amount, actor, key, " "));
        Assert.Throws<DomainException>(() => XpReversal.Create(original, XpGrantKind.Reversal, -amount, actor, key, "reason"));
    }

    [Theory]
    [InlineData(RecallRating.Again, 0)]
    [InlineData(RecallRating.Hard, 2)]
    [InlineData(RecallRating.Good, 2)]
    [InlineData(RecallRating.Easy, 2)]
    public void ReviewAwardsOnlyForSuccessfulRatingsAtTheDueBoundary(RecallRating rating, int expected)
    {
        var due = new DateTimeOffset(2026, 12, 4, 15, 0, 0, TimeSpan.Zero);
        var logId = Guid.NewGuid();
        Assert.Null(XpGrant.Review(logId, due, due.AddTicks(-1), rating));
        var atBoundary = XpGrant.Review(logId, due, due, rating);
        Assert.Equal(expected, atBoundary?.Delta ?? 0);
        if (atBoundary is not null)
            Assert.Equal($"srs-due:{logId:D}", atBoundary.SourceKey);
    }
}
