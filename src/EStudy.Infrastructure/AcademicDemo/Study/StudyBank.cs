using EStudy.Application.Common;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.AcademicDemo.Contracts;
using EStudy.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.AcademicDemo.AcademicCatalog;
using static EStudy.Infrastructure.AcademicDemo.AcademicStudy;
using static EStudy.Infrastructure.AcademicDemo.StudyProfiles;
using static EStudy.Infrastructure.AcademicDemo.StudyStorage;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class StudyBank(
    StudyDbContext db,
    AcademicCatalog catalog,
    AcademicVocabulary vocabulary,
    StudyProfiles profiles,
    TimeProvider clock
)
{
    public async Task<object> VocabularyOverviewAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var words = await vocabulary.WordsAsync(ct);
        var studied = (
            await db
                .Database.SqlQuery<string>(
                    $"""
                    SELECT DISTINCT CONVERT(nvarchar(240), answer.[key]) AS [Value]
                    FROM [academic].[Sessions] AS session
                    CROSS APPLY OPENJSON(session.[Payload], '$.answers') AS answer
                    WHERE session.[LearnerId] = {learner}
                      AND JSON_VALUE(session.[Payload], '$.status') = N'Completed'
                      AND JSON_VALUE(session.[Payload], '$.activity.module') = N'Vocabulary'
                      AND (JSON_VALUE(answer.[value], '$.earned') = N'1'
                           OR JSON_VALUE(answer.[value], '$.value') IN (N'confirmed', N'Good', N'Easy'))
                    """
                )
                .ToArrayAsync(ct)
        ).ToHashSet(StringComparer.Ordinal);

        object Count(IEnumerable<Word> subset)
        {
            var entries = subset.ToArray();
            return new
            {
                total = entries.Length,
                learned = entries.Count(word => studied.Contains(word.Id)),
            };
        }

        return new
        {
            total = words.Length,
            core = Count(AcademicVocabulary.InBank(words, "cot-loi")),
            advanced = Count(AcademicVocabulary.InBank(words, "nang-cao")),
            levels = new[] { "A1", "A2", "B1", "B2", "C1", "C2" }.ToDictionary(
                level => level,
                level =>
                    Count(
                        words.Where(word =>
                            AcademicVocabulary.HasLevel(word, level)
                        )
                    )
            ),
            topics = words
                .Where(word => word.Topic is not null)
                .GroupBy(word => word.Topic!)
                .ToDictionary(group => group.Key, group => Count(group)),
        };
    }

    public async Task SaveBankAsync(
        Guid learner,
        BankInput input,
        CancellationToken ct
    )
    {
        await using var tx = await db.BeginLearnerUpdateAsync(learner, ct);
        var (row, state) = await profiles.LoadAsync(learner, ct);
        RequireOnboarded(state);
        var (words, current) = await SnapshotAsync(learner, ct);
        var byTerm = words.ToDictionary(
            word => word.En,
            StringComparer.OrdinalIgnoreCase
        );
        var savedIds = current.Select(pair => pair.Word.Id).ToHashSet();
        if (input.Saved is { } saved)
        {
            var selected = BankWords(saved, 100, byTerm).ToArray();
            await UpdateBankAsync(
                learner,
                words,
                selected,
                clock.GetUtcNow(),
                ct
            );
            if (state.Bank.Count == 0)
                state.BankMigrated = true;
            savedIds = selected.Select(word => word.Id).ToHashSet();
            state.Sets = state
                .Sets.Select(set =>
                    set with
                    {
                        Words = set
                            .Words.Where(term =>
                                byTerm.TryGetValue(term, out var word)
                                && savedIds.Contains(word.Id)
                            )
                            .ToArray(),
                    }
                )
                .ToArray();
        }
        if (input.CustomSets is { } sets)
        {
            if (
                sets.Length > 20
                || sets.Any(set =>
                    set is null
                    || !Guid.TryParse(set.Id, out _)
                    || string.IsNullOrWhiteSpace(set.Name)
                    || set.Name.Trim().Length > 50
                    || set.Words is null
                )
                || sets.Select(set => set.Id).Distinct().Count() != sets.Length
                || sets.Select(set => SearchKey(set.Name)).Distinct().Count()
                    != sets.Length
            )
                throw Invalid("Bộ từ cần tên riêng từ 1 đến 50 ký tự.");
            state.Sets = sets.Select(set => new WordSet(
                    set.Id,
                    set.Name.Trim(),
                    BankWords(set.Words, 100, byTerm)
                        .Where(word => savedIds.Contains(word.Id))
                        .Select(word => word.En)
                        .ToArray()
                ))
                .ToArray();
        }
        if (input.DictionaryHistory is { } history)
            state.DictionaryHistory = BankWords(history, 20, byTerm)
                .Select(word => word.En)
                .ToArray();
        profiles.Save(learner, row, state);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw BankConflict();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is SqlException { Number: 2601 or 2627 } sql
                && sql.Message.Contains(
                    "UX_LearnerVocabulary_UserId_EntryId",
                    StringComparison.Ordinal
                )
            )
        {
            throw BankConflict();
        }
        await tx.CommitAsync(ct);
    }

    internal async Task<CatalogActivity> VocabularyActivityAsync(
        Guid learner,
        StartInput input,
        StudyProfile profile,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var template = catalog.Find("tu-vung", input.Mode) ?? throw Missing();
        if (input.WordIds is not { Length: > 0 and <= 100 })
            throw Missing();
        var requested = input.WordIds.ToHashSet();
        var words = await vocabulary.WordsAsync(ct);
        var byId = words.ToDictionary(word => word.Id);
        if (
            requested.Any(string.IsNullOrWhiteSpace)
            || !requested.All(byId.ContainsKey)
        )
            throw Invalid("Có từ không thuộc kho học liệu.");
        var source = input.ActivityId.Split('/')[1];
        var savedBank = source is "review" or "saved"
            ? await SavedBankAsync(learner, words, ct)
            : [];
        IEnumerable<string> allowed = source switch
        {
            "review" when input.Mode == "review" => savedBank
                .Where(pair => pair.Card.DueAt <= now)
                .Select(pair => pair.Word.Id),
            _ when input.Mode == "review" => [],
            "saved" => savedBank.Select(pair => pair.Word.Id),
            _ when source.StartsWith("set-", StringComparison.Ordinal) => words
                .Where(word =>
                    profile.Sets.Any(set =>
                        "set-" + set.Id == source && set.Words.Contains(word.En)
                    )
                )
                .Select(word => word.Id),
            _ when source.Length > 0 => AcademicVocabulary
                .InBank(words, source)
                .Select(word => word.Id),
            _ => [],
        };
        var ids = allowed.ToHashSet();
        if (!requested.IsSubsetOf(ids))
            throw Invalid(
                "Danh sách từ đã thay đổi. Hãy tải lại và chọn bài ôn."
            );
        var authoredItems = template
            .Items.Where(item =>
                requested.Contains(item.Id)
                && catalog.Words.TryGetValue(item.Id, out var original)
                && byId[item.Id] is var current
                && current.Vi == original.Vi
                && current.Ipa == original.Ipa
                && current.Example == original.Example
                && current.Trans == original.Trans
            )
            .ToArray();
        var authoredIds = authoredItems.Select(item => item.Id).ToHashSet();
        var items = authoredItems
            .Concat(
                words
                    .Where(word =>
                        requested.Contains(word.Id)
                        && !authoredIds.Contains(word.Id)
                    )
                    .Select(word =>
                        AcademicVocabulary.PracticeItem(word, words, input.Mode)
                    )
            )
            .ToArray();
        return template with
        {
            Id = input.ActivityId,
            CompletionKey = StudyKey(input.ActivityId),
            Items = items,
        };
    }

    private static IEnumerable<Word> BankWords(
        string[] terms,
        int max,
        IReadOnlyDictionary<string, Word> words
    )
    {
        if (
            terms.Length > max
            || terms.Any(term =>
                string.IsNullOrWhiteSpace(term) || !words.ContainsKey(term)
            )
        )
            throw Invalid("Danh sách từ chưa hợp lệ.");
        return terms.Select(term => words[term]).DistinctBy(word => word.Id);
    }

    internal async Task<(
        Word[] Words,
        (Word Word, LearnerVocabulary Card)[] Saved
    )> SnapshotAsync(Guid learner, CancellationToken ct)
    {
        var words = await vocabulary.WordsAsync(ct);
        return (words, await SavedBankAsync(learner, words, ct));
    }

    private async Task<(Word Word, LearnerVocabulary Card)[]> SavedBankAsync(
        Guid learner,
        Word[] words,
        CancellationToken ct
    )
    {
        var byEntry = words
            .Where(word => word.EntryId.HasValue)
            .ToDictionary(word => word.EntryId!.Value);
        var cards = await db.Set<LearnerVocabulary>()
            .AsNoTracking()
            .Where(card => card.UserId == learner && !card.IsSuspended)
            .OrderBy(card => card.AddedAt)
            .ThenBy(card => card.Id)
            .ToArrayAsync(ct);
        return cards
            .Where(card => byEntry.ContainsKey(card.EntryId))
            .Select(card => (byEntry[card.EntryId], card))
            .ToArray();
    }

    private async Task UpdateBankAsync(
        Guid learner,
        Word[] catalogue,
        Word[] selected,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var visible = catalogue
            .Where(word => word.EntryId.HasValue)
            .Select(word => word.EntryId!.Value)
            .ToHashSet();
        var wanted = selected
            .Where(word => word.EntryId.HasValue)
            .Select(word => word.EntryId!.Value)
            .ToHashSet();
        var cards = await db.Set<LearnerVocabulary>()
            .Where(card => card.UserId == learner)
            .ToArrayAsync(ct);
        var existing = cards
            .Where(card => visible.Contains(card.EntryId))
            .ToDictionary(card => card.EntryId);
        foreach (var card in existing.Values)
        {
            var suspend = !wanted.Contains(card.EntryId);
            if (card.IsSuspended != suspend)
                card.SetSuspended(suspend, Guid.NewGuid());
        }
        var missing = wanted.Except(existing.Keys).ToArray();
        if (missing.Length == 0)
            return;
        var entries = await db.Set<VocabularyEntry>()
            .AsNoTracking()
            .Where(entry =>
                missing.Contains(entry.Id) && entry.RetiredAt == null
            )
            .ToArrayAsync(ct);
        if (entries.Length != missing.Length)
            throw BankConflict();
        foreach (var entry in entries)
            db.Set<LearnerVocabulary>()
                .Add(
                    LearnerVocabulary.Add(
                        Guid.NewGuid(),
                        learner,
                        entry,
                        Guid.NewGuid(),
                        now
                    )
                );
    }

    internal async Task MigrateStudyBanksAsync(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync(
            """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'EStudy:AcademicVocabularyMigration', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'Could not lock Academic vocabulary migration.', 1;
            """,
            ct
        );
        var words = (await vocabulary.WordsAsync(ct))
            .Where(word => word.EntryId.HasValue)
            .ToDictionary(word => word.Id, word => word.EntryId!.Value);
        var candidates = await db.Set<AcademicLearner>()
            .Where(row =>
                row.Payload.Contains("\"bank\":")
                && !row.Payload.Contains("\"bank\":{},")
            )
            .OrderBy(row => row.Id)
            .ToArrayAsync(ct);
        foreach (var row in candidates)
        {
            var profile = Decode<StudyProfile>(row.Payload);
            var legacy = profile
                .Bank.Where(pair => words.ContainsKey(pair.Key))
                .ToArray();
            if (legacy.Length == 0)
                continue;
            var entryIds = legacy.Select(pair => words[pair.Key]).ToArray();
            var cards = await db.Set<LearnerVocabulary>()
                .Where(card =>
                    card.UserId == row.Id && entryIds.Contains(card.EntryId)
                )
                .ToDictionaryAsync(card => card.EntryId, ct);
            var entries = await db.Set<VocabularyEntry>()
                .AsNoTracking()
                .Where(entry =>
                    entryIds.Contains(entry.Id) && entry.RetiredAt == null
                )
                .ToDictionaryAsync(entry => entry.Id, ct);
            var payloads = await db.Set<AcademicSession>()
                .AsNoTracking()
                .Where(session =>
                    session.LearnerId == row.Id
                    && session.Payload.Contains("\"mode\":\"review\"")
                )
                .Select(session => session.Payload)
                .ToArrayAsync(ct);
            var reviews = payloads
                .Select(Decode<StudySessionState>)
                .SelectMany(session => session.Answers)
                .GroupBy(answer => answer.Key, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group =>
                        group.Max(answer =>
                            (DateTimeOffset?)answer.Value.AnsweredAt
                        ),
                    StringComparer.Ordinal
                );
            foreach (var pair in legacy)
            {
                if (!entries.TryGetValue(words[pair.Key], out var entry))
                    continue;
                var reviewedAt = reviews.GetValueOrDefault(pair.Key);
                if (!cards.TryGetValue(entry.Id, out var card))
                {
                    card = LearnerVocabulary.Add(
                        Guid.NewGuid(),
                        row.Id,
                        entry,
                        Guid.NewGuid(),
                        reviewedAt ?? pair.Value.DueAt
                    );
                    db.Set<LearnerVocabulary>().Add(card);
                    card.ImportSchedule(
                        new(pair.Value.Stage, pair.Value.DueAt),
                        reviewedAt,
                        Guid.NewGuid()
                    );
                }
                else if (
                    !card.IsSuspended
                    && (
                        reviewedAt.HasValue
                            && (
                                !card.LastReviewedAt.HasValue
                                || reviewedAt > card.LastReviewedAt
                            )
                        || !reviewedAt.HasValue
                            && !card.LastReviewedAt.HasValue
                            && pair.Value.DueAt < card.AddedAt
                    )
                )
                    card.ImportSchedule(
                        new(pair.Value.Stage, pair.Value.DueAt),
                        reviewedAt,
                        Guid.NewGuid()
                    );
                profile.Bank.Remove(pair.Key);
            }
            profile.BankMigrated = true;
            profiles.Save(row.Id, row, profile);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static UseCaseException BankConflict() =>
        new(
            409,
            "retention.bank_changed",
            "Kho từ vừa thay đổi. Hãy tải lại để tiếp tục."
        );
}
