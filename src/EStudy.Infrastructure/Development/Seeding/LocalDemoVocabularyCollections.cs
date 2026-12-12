using EStudy.Domain.Content;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Development.Seeding;

internal static class LocalDemoVocabularyCollections
{
    public static async Task StageAsync(
        StudyDbContext db,
        IReadOnlyList<VocabularyEntry> entries,
        CancellationToken ct
    )
    {
        var travel = new VocabularyCollectionRow(
            Guid.Parse("94165d6d-3a30-419f-80a0-316f2e194ec6"),
            "di-lai-hang-ngay",
            "Đi lại hằng ngày",
            true
        );
        var appointments = new VocabularyCollectionRow(
            Guid.Parse("3efd4820-0b54-4a17-8c39-4e0812578f84"),
            "hoc-tap-va-lich-hen",
            "Học tập và lịch hẹn",
            true
        );
        var collections = new[] { travel, appointments };
        var groups = new[]
        {
            Group(
                "f1d6894f-9afd-4b9c-8d39-445a56d8a3db",
                travel,
                "Nhà ga và vé",
                ProficiencyLevel.A1,
                "travel",
                1,
                "noun-rail",
                "noun-travel",
                "adj-low-sound"
            ),
            Group(
                "7f733429-b53d-4fd1-989a-f9e5728e3df4",
                travel,
                "Đặt chỗ",
                ProficiencyLevel.A2,
                "travel",
                2,
                "verb-reserve",
                "noun-travel",
                "noun-rail-boarding",
                "noun-payment-record"
            ),
            Group(
                "ca99242c-1c0d-4954-8de6-ab84f7a1791b",
                travel,
                "Đổi lịch trình",
                ProficiencyLevel.B1,
                "travel",
                3,
                "phrase-punctual",
                "verb-change-time",
                "noun-returned-payment",
                "verb-change-transit"
            ),
            Group(
                "4b5cd02e-ff26-4cfb-99fc-ac71cb1834b3",
                appointments,
                "Trong lớp học",
                ProficiencyLevel.A1,
                "vocabulary",
                1,
                "noun-reading",
                "adj-low-sound"
            ),
            Group(
                "597851e1-5fad-4b60-b203-cad1fe3ef931",
                appointments,
                "Xác nhận cuộc hẹn",
                ProficiencyLevel.B1,
                "speaking",
                2,
                "verb-verify-arrangement",
                "verb-change-time",
                "phrase-punctual"
            ),
        };
        var collectionIds = collections
            .Select(collection => collection.Id)
            .ToArray();
        var collectionSlugs = collections
            .Select(collection => collection.Slug)
            .ToArray();
        var groupIds = groups.Select(group => group.Row.Id).ToArray();
        var storedCollections = await db.Set<VocabularyCollectionRow>()
            .AsNoTracking()
            .Where(collection =>
                collectionIds.Contains(collection.Id)
                || collectionSlugs.Contains(collection.Slug)
            )
            .ToDictionaryAsync(collection => collection.Id, ct);
        var storedGroups = await db.Set<VocabularyGroupRow>()
            .AsNoTracking()
            .Where(group => groupIds.Contains(group.Id))
            .ToDictionaryAsync(group => group.Id, ct);
        var storedMemberships = await db.Set<VocabularyGroupEntryRow>()
            .AsNoTracking()
            .Where(entry => groupIds.Contains(entry.GroupId))
            .ToDictionaryAsync(entry => (entry.GroupId, entry.EntryId), ct);
        var senseIds = entries.ToDictionary(
            entry => entry.SenseKey,
            entry => entry.Id,
            StringComparer.Ordinal
        );

        foreach (var collection in collections)
        {
            if (
                storedCollections.Values.Any(stored =>
                    stored.Slug == collection.Slug && stored.Id != collection.Id
                )
            )
                throw new InvalidOperationException(
                    "A demo vocabulary collection slug is already in use."
                );
            Stage(db, collection, storedCollections, collection.Id);
        }
        foreach (var (group, senses) in groups)
        {
            Stage(db, group, storedGroups, group.Id);
            for (var index = 0; index < senses.Length; index++)
            {
                var entryId = senseIds[senses[index]];
                var membership = new VocabularyGroupEntryRow(
                    group.Id,
                    entryId,
                    index + 1
                );
                Stage(db, membership, storedMemberships, (group.Id, entryId));
            }
        }
    }

    private static (VocabularyGroupRow Row, string[] Senses) Group(
        string id,
        VocabularyCollectionRow collection,
        string title,
        ProficiencyLevel level,
        string topic,
        int position,
        params string[] senses
    ) =>
        (
            new VocabularyGroupRow(
                Guid.Parse(id),
                collection.Id,
                title,
                level,
                Topic.FromSlug(topic).Id,
                position
            ),
            senses
        );

    private static void Stage<TRow, TKey>(
        StudyDbContext db,
        TRow row,
        IReadOnlyDictionary<TKey, TRow> existing,
        TKey key
    )
        where TRow : class
        where TKey : notnull
    {
        if (!existing.TryGetValue(key, out var prior))
            db.Set<TRow>().Add(row);
        else if (!EqualityComparer<TRow>.Default.Equals(prior, row))
            throw new InvalidOperationException(
                "A demo vocabulary collection record already has different metadata."
            );
    }
}
