using EStudy.Domain.Common;
using EStudy.Domain.Governance;

namespace EStudy.Domain.UnitTests;

public sealed class CourseReviewTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void RatingOutsideRangeIsRejected(int rating)
    {
        Assert.Equal("reviews.invalid_rating", Assert.Throws<DomainException>(() => Create(rating)).Code);
    }

    [Fact]
    public void ChangeKeepsLogicalIdentityAndCreationTime()
    {
        var review = Create(1, " First ");
        var id = review.Id;
        var user = review.UserId;
        var course = review.CourseId;
        var revision = Guid.NewGuid();
        var later = DateTimeOffset.UnixEpoch.AddMinutes(1);
        Assert.True(review.ChangeRating(5, " Updated ", revision, later));
        Assert.Equal(id, review.Id);
        Assert.Equal(user, review.UserId);
        Assert.Equal(course, review.CourseId);
        Assert.Equal(DateTimeOffset.UnixEpoch, review.CreatedAt);
        Assert.Equal(later, review.UpdatedAt);
        Assert.Equal(5, review.Rating);
        Assert.Equal("Updated", review.Body);
        Assert.Equal(revision, review.Revision);
    }

    [Fact]
    public void ReplayWithNormalizedContentDoesNotChangeRevision()
    {
        var review = Create(3, " ");
        var revision = review.Revision;
        Assert.False(review.ChangeRating(3, null, Guid.NewGuid(), DateTimeOffset.UnixEpoch.AddHours(1)));
        Assert.Equal(revision, review.Revision);
        Assert.Equal(DateTimeOffset.UnixEpoch, review.UpdatedAt);
        Assert.Null(review.Body);
    }

    [Fact]
    public void InvalidUpdateDoesNotChangeAnything()
    {
        var review = Create(4, "Original");
        var revision = review.Revision;
        Assert.Equal("reviews.invalid_body", Assert.Throws<DomainException>(() =>
            review.ChangeRating(2, new string('x', 2001), Guid.NewGuid(), DateTimeOffset.UnixEpoch)).Code);
        Assert.Equal(4, review.Rating);
        Assert.Equal("Original", review.Body);
        Assert.Equal(revision, review.Revision);
        Assert.Equal(DateTimeOffset.UnixEpoch, review.UpdatedAt);
    }

    [Fact]
    public void BodyAtLimitIsAllowed()
    {
        Assert.Equal(2000, Create(5, new string('x', 2000)).Body!.Length);
    }

    private static CourseReview Create(int rating, string? body = null) =>
        CourseReview.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), rating, body, Guid.NewGuid(), DateTimeOffset.UnixEpoch, Guid.NewGuid());
}
