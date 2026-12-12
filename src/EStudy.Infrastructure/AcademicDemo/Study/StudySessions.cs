using EStudy.Application.Identity;
using EStudy.Application.Retention;
using EStudy.Domain.Engagement;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.AcademicDemo.Contracts;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.AcademicDemo.AcademicStudy;
using static EStudy.Infrastructure.AcademicDemo.StudySessionResults;
using static EStudy.Infrastructure.AcademicDemo.StudyStorage;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class StudySessions(
    StudyDbContext db,
    StudyProfiles profiles,
    StudyBank bank,
    StudyCurriculum curriculum,
    AcademicMaterials materials,
    ReviewUseCases reviews,
    TimeProvider clock
)
{
    public async Task<object> StartAsync(
        Guid learner,
        StartInput input,
        CancellationToken ct
    ) => Project(await StartSessionAsync(learner, input, ct));

    internal async Task<StudySessionState> StartSessionAsync(
        Guid learner,
        StartInput input,
        CancellationToken ct
    )
    {
        if (
            string.IsNullOrWhiteSpace(input.ActivityId)
            || input.ActivityId.Length > 240
            || input.Intent is not (null or "Study" or "Practice" or "Test")
        )
            throw Invalid("Phiên học chưa hợp lệ.");
        var intent = input.Intent ?? "Study";
        await using var tx = await db.BeginLearnerUpdateAsync(learner, ct);
        var (_, profile) = await profiles.LoadAsync(learner, ct);
        StudyProfiles.RequireOnboarded(profile);
        var now = clock.GetUtcNow();
        if (input.RetrySessionId is null && input.Resume != false)
        {
            var resumed = await ResumeAsync(learner, input, intent, ct);
            if (resumed is not null)
                return resumed;
        }

        CatalogActivity activity;
        if (input.RetrySessionId is { } retry)
        {
            var sourceRow = await db.Set<AcademicSession>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    row => row.Id == retry && row.LearnerId == learner,
                    ct
                )
                ?? throw Missing();
            activity = Decode<StudySessionState>(sourceRow.Payload)
                .RetryActivity(retry);
            intent = "Practice";
        }
        else if (
            input.ActivityId.StartsWith(
                StudyCurriculum.CurriculumVocabularyPrefix,
                StringComparison.Ordinal
            )
        )
            activity = await curriculum.CurriculumVocabularyActivityAsync(
                learner,
                input,
                ct
            );
        else if (
            input.ActivityId.StartsWith("tu-vung/", StringComparison.Ordinal)
        )
            activity = await bank.VocabularyActivityAsync(
                learner,
                input,
                profile,
                now,
                ct
            );
        else
            activity = await materials.FindActivityAsync(
                input.ActivityId,
                input.Mode,
                ct
            ) ?? throw Missing();

        var state = StudySessionState.Start(
            activity,
            intent,
            input.RetrySessionId.HasValue,
            now
        );
        await InsertAsync(learner, state, now, ct);
        await tx.CommitAsync(ct);
        return state;
    }

    private async Task<StudySessionState?> ResumeAsync(
        Guid learner,
        StartInput input,
        string intent,
        CancellationToken ct
    )
    {
        var resumed = await db.Set<AcademicSession>()
            .FromSqlInterpolated(
                $"""
                SELECT * FROM [academic].[Sessions] WHERE [LearnerId] = {learner}
                    AND JSON_VALUE([Payload], '$.status') = N'InProgress'
                    AND JSON_VALUE([Payload], '$.activity.id') COLLATE Latin1_General_100_BIN2 = {input.ActivityId}
                    AND JSON_VALUE([Payload], '$.activity.mode') COLLATE Latin1_General_100_BIN2 = {input.Mode}
                    AND JSON_VALUE([Payload], '$.intent') = {intent}
                """
            )
            .AsNoTracking()
            .OrderByDescending(row => row.UpdatedAt)
            .ThenBy(row => row.Id)
            .FirstOrDefaultAsync(ct);
        return resumed is null
            ? null
            : Decode<StudySessionState>(resumed.Payload);
    }

    internal async Task InsertAsync(
        Guid learner,
        StudySessionState state,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        if (state.Status == "Completed")
            await GrantCompletionXpAsync(learner, state, now, ct);
        db.Set<AcademicSession>()
            .Add(
                new()
                {
                    Id = state.Id,
                    LearnerId = learner,
                    UpdatedAt = now,
                    Payload = Encode(state),
                }
            );
        await db.SaveChangesAsync(ct);
    }

    public async Task<object> UpdateAsync(
        Guid learner,
        Guid id,
        SessionInput input,
        CancellationToken ct
    )
    {
        await using var tx = await db.BeginLearnerUpdateAsync(learner, ct);
        var row = await db.Set<AcademicSession>()
            .SingleOrDefaultAsync(x => x.Id == id && x.LearnerId == learner, ct)
            ?? throw Missing();
        var state = Decode<StudySessionState>(row.Payload);
        var now = clock.GetUtcNow();
        var change = state.Apply(input, now);
        if (!change.Changed)
            return new
            {
                session = Project(state),
                changed = false,
                xpGranted = 0,
            };

        var xp = change.Review is { } review
            ? await RateAsync(
                learner,
                state.Id,
                review.ItemId,
                review.Rating,
                now,
                ct
            )
            : 0;
        if (state.Status == "Completed")
            xp = await GrantCompletionXpAsync(learner, state, now, ct);
        row.Payload = Encode(state);
        row.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new
        {
            session = Project(state),
            changed = true,
            xpGranted = xp,
        };
    }

    private async Task<int> GrantCompletionXpAsync(
        Guid learner,
        StudySessionState state,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        if (state.XpReason != StudyXpReason.Completion)
            return 0;
        var grant = XpGrant.SelfStudyCompleted(state.Activity.CompletionKey);
        if (
            await db.Set<XpLedgerEntry>()
                .AnyAsync(
                    x =>
                        x.LearnerId == learner
                        && x.SourceKey == grant.SourceKey,
                    ct
                )
        )
            return 0;
        db.Set<XpLedgerEntry>().Add(new(learner, grant, state.Id, now));
        return grant.Delta;
    }

    private async Task<int> RateAsync(
        Guid learner,
        Guid sessionId,
        string itemId,
        RecallRating rating,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var entryId = await materials.ReviewEntryIdAsync(itemId, ct);
        var card = entryId is null
            ? null
            : await db.Set<LearnerVocabulary>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    saved =>
                        saved.UserId == learner
                        && saved.EntryId == entryId.Value
                        && !saved.IsSuspended,
                    ct
                );
        if (card is null)
            throw Invalid("Từ này đã được bỏ lưu.");
        if (card.DueAt > now)
            throw Invalid("Từ này đã được ôn. Hãy cập nhật danh sách đến hạn.");
        var requestKey = ReviewRequestKey(sessionId, itemId);
        var result = await reviews.ReviewAsync(
            new Actor(learner, new HashSet<string>()),
            card.Id,
            new(rating.ToString(), requestKey, card.Revision),
            ct
        );
        return XpGrant
            .Review(result.Id, result.PreviousDueAt, result.ReviewedAt, rating)
            ?.Delta
            ?? 0;
    }

    internal static string ReviewRequestKey(Guid sessionId, string itemId) =>
        AcademicBootstrap
            .Stable($"review:{sessionId:D}:{itemId}")
            .ToString("N");
}
