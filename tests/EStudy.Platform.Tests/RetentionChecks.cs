using EStudy.Application.Catalog;
using EStudy.Application.Learning.Attempts;
using EStudy.Application.Retention.Cards;
using EStudy.Application.Retention.Lexicon;
using EStudy.Domain.Engagement.Planning;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static PlatformAssert;

internal static class RetentionChecks
{
    internal static async Task RunAsync(
        IServiceProvider app,
        PlatformUsers users,
        CancellationToken ct
    )
    {
        var admin = users.Admin;
        var learner = users.Learner;
        var friend = users.Friend;
        var db = app.GetRequiredService<PlatformDbContext>();

        var catalog = app.GetRequiredService<CatalogService>();
        var lessons = app.GetRequiredService<LessonService>();
        var attempts = app.GetRequiredService<AttemptService>();
        var lexicon = app.GetRequiredService<LexiconService>();
        var cards = app.GetRequiredService<CardService>();
        var media = await catalog.RegisterAssetAsync(
            admin,
            "Audio",
            "private/sample.wav",
            "EStudy",
            "Original",
            2000,
            ct
        );
        await catalog.ApproveAssetAsync(admin, media.Id, ct);
        var entry = await lexicon.CreateEntryAsync(
            admin,
            "bank",
            "noun",
            1,
            ct
        );
        entry = await lexicon.EditAsync(
            admin,
            entry.Id,
            entry.Stamp,
            new(
                null,
                null,
                null,
                null,
                "Example",
                null,
                "bæŋk",
                null,
                media.Id
            ),
            ct
        );
        var money = await lexicon.AddSenseAsync(
            admin,
            entry.Id,
            1,
            1,
            "ngân hàng",
            ct
        );
        var river = await lexicon.AddSenseAsync(
            admin,
            entry.Id,
            2,
            2,
            "bờ sông",
            ct
        );
        await lexicon.AddUsageAsync(
            admin,
            entry.Id,
            river.Id,
            "Example",
            "The river bank",
            null,
            1,
            null,
            ct
        );
        var suffix = await lexicon.CreateAffixAsync(
            admin,
            "Suffix",
            "-er",
            "người",
            ct
        );
        await lexicon.AttachAffixAsync(admin, entry.Id, suffix.Id, 1, ct);
        await lexicon.CreateSoundAsync(
            admin,
            "US",
            "æ",
            "vowel",
            1,
            1,
            null,
            media.Id,
            money.Id,
            ct
        );
        await lexicon.PublishAsync(admin, entry.Id, entry.Stamp, ct);
        var word = (await lexicon.LookupAsync(learner, "bank", ct)).Single();
        Check(
            word.Senses.Count == 2
                && word.Usages.Single().SenseId == river.Id
                && word.Affixes.Single().Id == suffix.Id
                && word.AudioUsId == media.Id
                && (await lexicon.SoundsAsync(learner, "US", ct))
                    .Single()
                    .AudioId == media.Id,
            "two meanings, usage, affix and available pronunciation"
        );
        var firstDeck = await cards.CreateDeckAsync(learner, "A", ct);
        var secondDeck = await cards.CreateDeckAsync(learner, "B", ct);
        var card = await cards.AddSenseAsync(
            learner,
            firstDeck.Id,
            money.Id,
            ct
        );
        var linked = await cards.AddSenseAsync(
            learner,
            secondDeck.Id,
            money.Id,
            ct
        );
        var different = await cards.AddSenseAsync(
            learner,
            secondDeck.Id,
            river.Id,
            ct
        );
        await cards.SetMembershipAsync(
            learner,
            firstDeck.Id,
            card.Id,
            false,
            ct
        );
        Check(
            card.Id == linked.Id
                && card.Id != different.Id
                && (
                    await cards.CardsAsync(learner, secondDeck.Id, true, 10, ct)
                ).Count == 2,
            "one schedule per sense across decks"
        );
        var reviewId = Guid.NewGuid();
        var reviewed = await cards.ReviewAsync(
            learner,
            card.Id,
            reviewId,
            RecallRating.Good,
            card.Stamp,
            ct
        );
        var receipt = await cards.ReviewAsync(
            learner,
            card.Id,
            reviewId,
            RecallRating.Good,
            card.Stamp,
            ct
        );
        var forgotten = await cards.ReviewAsync(
            learner,
            different.Id,
            Guid.NewGuid(),
            RecallRating.Again,
            different.Stamp,
            ct
        );
        Check(
            reviewed.Points == 2
                && reviewed.Review.Id == receipt.Review.Id
                && forgotten.Points == 0
                && await db.Set<XpAward>()
                    .CountAsync(x => x.Kind == "DueReview") == 1,
            "one due reward and idempotent review"
        );
        await Denied(
            () =>
                cards.ReviewAsync(
                    learner,
                    card.Id,
                    reviewId,
                    RecallRating.Again,
                    card.Stamp,
                    ct
                ),
            "review.conflicting_request"
        );

        var audioLesson = await lessons.CreateAsync(
            admin,
            "Pronounce",
            null,
            null,
            null,
            ct
        );
        var audioDraft = await lessons.DraftAsync(
            admin,
            audioLesson.Id,
            new(
                "Sounds",
                1,
                4,
                "AllRequired",
                [new("Audio", AssetId: media.Id)]
            ),
            ct
        );
        await lessons.PublishAsync(
            admin,
            audioLesson.Id,
            audioDraft.Id,
            audioDraft.Stamp,
            ct
        );
        var audio = await attempts.StartAsync(
            learner,
            new(audioLesson.Id, Guid.NewGuid()),
            ct
        );
        Check(
            await attempts.ResolveAttemptMediaAsync(
                learner,
                audio.AttemptId,
                media.Id,
                ct
            ) == media.Location,
            "private media resolves for authorized attempt"
        );
        await Denied(
            () =>
                attempts.ResolveAttemptMediaAsync(
                    friend,
                    audio.AttemptId,
                    media.Id,
                    ct
                ),
            "content.not_found"
        );
        await catalog.BlockAssetAsync(admin, media.Id, "withdrawal", ct);
        await Denied(
            () =>
                attempts.ResolveAttemptMediaAsync(
                    learner,
                    audio.AttemptId,
                    media.Id,
                    ct
                ),
            "content.not_found"
        );
        await Denied(
            () => attempts.ReadAsync(learner, audio.AttemptId, ct),
            "content.not_found"
        );
        await Denied(
            () => lexicon.ResolveAudioAsync(learner, media.Id, ct),
            "lexicon.audio_unavailable"
        );
        Check(
            (await lexicon.LookupAsync(learner, "bank", ct)).Single()
                is { AudioUsId: null, Senses.Count: 2 },
            "revocation retains dictionary meanings"
        );
    }
}
