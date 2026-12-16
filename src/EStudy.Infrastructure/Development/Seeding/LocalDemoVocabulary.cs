using EStudy.Domain.Retention;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
using EStudy.Infrastructure.Retention.Library;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Development.Seeding;

public static class LocalDemoVocabulary
{
    private const string Attribution = "Nội dung tự biên soạn cho EStudy V3";
    private const string Evidence =
        "Kho mã EStudy V3: LocalDemoVocabulary.cs và docs/delivery/demo-vocabulary.md.";

    public static async Task SeedAsync(
        IServiceProvider services,
        CancellationToken ct = default
    )
    {
        if (!services.GetRequiredService<IHostEnvironment>().IsDevelopment())
            throw new InvalidOperationException(
                "Demo vocabulary requires Development."
            );

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StudyDbContext>();
        LocalDemoDatabase.Require(db);

        var entries = Entries();
        var ids = entries.Select(entry => entry.Id).ToArray();
        var terms = entries
            .Select(entry => entry.NormalizedTerm)
            .Distinct()
            .ToArray();
        await using var transaction = await db.Database.BeginTransactionAsync(
            ct
        );
        await db.Database.ExecuteSqlRawAsync(
            """
            DECLARE @lockResult int;
            EXEC @lockResult = sys.sp_getapplock
                @Resource = N'EStudy:DemoVocabulary', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @lockResult < 0 THROW 51000, 'Could not lock the demo vocabulary catalogue.', 1;
            """,
            ct
        );

        var catalogue = db.Set<VocabularyEntry>();
        var existing = await catalogue
            .AsNoTracking()
            .Where(entry =>
                ids.Contains(entry.Id)
                || (
                    entry.LanguageCode == "en"
                    && terms.Contains(entry.NormalizedTerm)
                )
            )
            .Select(entry => new
            {
                entry.Id,
                entry.LanguageCode,
                entry.NormalizedTerm,
                entry.SenseKey,
            })
            .ToListAsync(ct);
        var entriesById = existing.ToDictionary(
            entry => entry.Id,
            entry => (entry.LanguageCode, entry.NormalizedTerm, entry.SenseKey)
        );
        var existingSenses = entriesById.Values.ToHashSet();
        foreach (var entry in entries)
        {
            var sense = (
                entry.LanguageCode,
                entry.NormalizedTerm,
                entry.SenseKey
            );
            if (entriesById.TryGetValue(entry.Id, out var storedSense))
            {
                if (storedSense != sense)
                    throw new InvalidOperationException(
                        "A demo vocabulary ID already identifies a different sense."
                    );
                continue;
            }
            if (existingSenses.Contains(sense))
                throw new InvalidOperationException(
                    "A demo vocabulary sense already has another identity."
                );
            catalogue.Add(entry);
        }
        await LocalDemoVocabularyCollections.StageAsync(db, entries, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static VocabularyEntry[] Entries() =>
        [
            Entry(
                "5d9e6762-f3f7-5680-9c18-c35014463476",
                "station",
                "noun-rail",
                "noun",
                "ga tàu, nơi tàu dừng để đón và trả khách",
                "The station is across from the flower shop."
            ),
            Entry(
                "afaf31b8-657d-54c0-9166-c37345565f27",
                "ticket",
                "noun-travel",
                "noun",
                "vé đi lại",
                "Keep your ticket until you leave the station."
            ),
            Entry(
                "bfa53948-e162-5e00-8bac-f80d574eaf6e",
                "book",
                "noun-reading",
                "noun",
                "cuốn sách để đọc",
                "I keep a small book in my blue bag."
            ),
            Entry(
                "089db93a-0a7a-51e2-baab-325db283c756",
                "quiet",
                "adj-low-sound",
                "adjective",
                "yên tĩnh, ít tiếng ồn",
                "This room is quiet before lunch."
            ),
            Entry(
                "94e55ad1-55be-56eb-967e-6e75859abb6d",
                "book",
                "verb-reserve",
                "verb",
                "đặt trước chỗ, phòng hoặc vé",
                "Can we book two seats for the morning train?"
            ),
            Entry(
                "3a7cd941-ef18-5338-87a0-11fa654029fc",
                "platform",
                "noun-rail-boarding",
                "noun",
                "sân ga nơi hành khách lên xuống tàu",
                "Our train leaves from platform four."
            ),
            Entry(
                "ce3296a0-6959-5930-8cb4-825f62555e05",
                "receipt",
                "noun-payment-record",
                "noun",
                "biên lai thanh toán",
                "I put the receipt in my wallet."
            ),
            Entry(
                "412b5864-4b04-5fc8-afb4-4c14c89348b9",
                "on time",
                "phrase-punctual",
                "adverbial phrase",
                "đúng giờ, không đến muộn",
                "The bus arrived on time despite the rain."
            ),
            Entry(
                "aa2e7c3e-63e3-5eb8-abec-1ba8c1366004",
                "confirm",
                "verb-verify-arrangement",
                "verb",
                "xác nhận một thông tin hoặc lịch đã hẹn",
                "Please confirm the meeting time before you leave."
            ),
            Entry(
                "c14e53fe-aee7-54cb-bf6c-6307e5479992",
                "reschedule",
                "verb-change-time",
                "verb",
                "dời lịch sang một giờ hoặc ngày khác",
                "We need to reschedule the lesson because the room is being painted."
            ),
            Entry(
                "eac3470b-9b98-5228-ad65-7eebeda80b86",
                "refund",
                "noun-returned-payment",
                "noun",
                "khoản tiền được hoàn lại",
                "She requested a refund for the cancelled trip."
            ),
            Entry(
                "2cc3bebf-301c-5fbd-b507-1ebd91445b06",
                "transfer",
                "verb-change-transit",
                "verb",
                "chuyển sang tuyến hoặc phương tiện khác trong hành trình",
                "Transfer to the green line after the river crossing."
            ),
        ];

    private static VocabularyEntry Entry(
        string id,
        string term,
        string senseKey,
        string partOfSpeech,
        string meaning,
        string example
    ) =>
        VocabularyEntry.Create(
            Guid.Parse(id),
            "en",
            senseKey,
            term,
            meaning,
            new VocabularyLicense(
                VocabularySourceMetadata.LegacySource,
                VocabularySourceMetadata.AuthoredLicense,
                Attribution,
                Evidence
            ),
            Guid.NewGuid(),
            partOfSpeech: partOfSpeech,
            example: example
        );
}
