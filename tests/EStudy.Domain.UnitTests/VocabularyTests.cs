using EStudy.Domain.Common;
using EStudy.Domain.Retention;

namespace EStudy.Domain.UnitTests;

public sealed class VocabularyTests
{
    private static VocabularyEntry Entry(string sense = "noun-1", string? license = "test-only",
        string? audioUrl = null, string? audioLicense = null) =>
        VocabularyEntry.Create(Guid.NewGuid(), "EN", sense, "Bank", "Synthetic meaning",
            "Synthetic fixture (not for import)", license!, "Test fixture", "synthetic evidence", Guid.NewGuid(), ipa: "bæŋk",
            audioUrl: audioUrl, audioSource: audioUrl is null ? null : "Test source",
            audioAccent: audioUrl is null ? null : "US", audioLicenseEvidence: audioUrl is null ? null : "synthetic evidence",
            audioLicenseCode: audioLicense, audioAttribution: audioUrl is null ? null : "Test fixture");

    [Fact]
    public void SensesHaveIndependentIdentityAndNormalizedTerm()
    {
        var first = Entry();
        var second = Entry("noun-2");
        Assert.NotEqual(first.Id, second.Id);
        Assert.NotEqual(first.SenseKey, second.SenseKey);
        Assert.Equal(first.NormalizedTerm, second.NormalizedTerm);
        Assert.Equal("bank", first.NormalizedTerm);
        Assert.Equal("en", first.LanguageCode);
    }

    [Fact]
    public void NoAudioIsValidAndDoesNotInventMedia()
    {
        var entry = Entry();
        Assert.Null(entry.AudioUrl);
        Assert.Null(entry.AudioLicenseCode);
        Assert.Equal("bæŋk", entry.Ipa);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void MissingLicenseRejected(string? license) =>
        Assert.Equal("retention.invalid_license", Assert.Throws<DomainException>(() => Entry(license: license)).Code);

    [Fact]
    public void AudioRequiresItsOwnLicense() =>
        Assert.Equal("retention.invalid_audio_license", Assert.Throws<DomainException>(() =>
            Entry(audioUrl: "/api/v1/media/33333333-3333-3333-3333-333333333333")).Code);

    [Fact]
    public void AudioCannotUseAnUnsafeScheme() =>
        Assert.Equal("retention.invalid_audio_url", Assert.Throws<DomainException>(() =>
            Entry(audioUrl: "javascript:alert(1)", audioLicense: "test-only")).Code);

    [Fact]
    public void AddStartsAtStageZeroAndDueNowInUtc()
    {
        var now = new DateTimeOffset(2026, 12, 3, 14, 20, 0, TimeSpan.FromHours(7));
        var owner = Guid.NewGuid();
        var entry = Entry();
        var item = LearnerVocabulary.Add(Guid.NewGuid(), owner, entry, Guid.NewGuid(), now);
        Assert.Equal(owner, item.UserId);
        Assert.Equal(entry.Id, item.EntryId);
        Assert.Equal(0, item.Stage);
        Assert.Equal(now.ToUniversalTime(), item.DueAt);
        Assert.Equal(TimeSpan.Zero, item.DueAt.Offset);
        Assert.Equal(item.AddedAt, item.DueAt);
        Assert.Null(item.LastReviewedAt);
        Assert.False(item.IsSuspended);
        Assert.Equal(LearnerVocabulary.InitialPolicyVersion, item.PolicyVersion);
    }
}
