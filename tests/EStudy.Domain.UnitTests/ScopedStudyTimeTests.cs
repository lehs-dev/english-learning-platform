using EStudy.Domain.Engagement;

namespace EStudy.Domain.UnitTests;

public sealed class ScopedStudyTimeTests
{
    [Fact]
    public void UnionDoesNotDoubleCountOverlapsOrFillGaps()
    {
        var at = DateTimeOffset.Parse("2026-01-01T12:00:00Z");
        Assert.Equal(75L, ScopedStudyTime.Seconds([
            (at.AddSeconds(90), at.AddSeconds(105)),
            (at, at.AddSeconds(40)),
            (at.AddSeconds(30), at.AddSeconds(60)),
            (at, at.AddSeconds(40))
        ]));
        Assert.Equal(0L, ScopedStudyTime.Seconds([]));
    }
}
