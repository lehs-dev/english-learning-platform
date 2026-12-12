using EStudy.Application.Learning;
using EStudy.Application.Retention;
using EStudy.Domain.Curricula;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.AcademicDemo.Contracts;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.AcademicDemo.AcademicStudy;
using static EStudy.Infrastructure.AcademicDemo.StudyStorage;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class StudyCurriculum(
    StudyDbContext db,
    ICurriculumQueries curricula,
    IVocabularyCollectionQueries collections,
    TimeProvider clock
)
{
    internal const string CurriculumVocabularyPrefix = "tu-vung/giao-trinh-";

    public async Task<CurriculumVocabulary> CurriculumVocabularyAsync(
        Guid learner,
        Guid groupId,
        CancellationToken ct
    )
    {
        var now = clock.GetUtcNow();
        var group = await (
            from selection in db.Set<LearnerPathSelection>().AsNoTracking()
            join version in db.Set<CurriculumVersion>()
                on selection.CurriculumVersionId equals version.Id
            join item in db.Set<CurriculumItem>()
                on selection.CurriculumVersionId equals item.CurriculumVersionId
            join row in db.Set<VocabularyGroupRow>()
                on item.VocabularyGroupId equals (Guid?)row.Id
            join collection in db.Set<VocabularyCollectionRow>()
                on row.CollectionId equals collection.Id
            where
                selection.LearnerId == learner
                && selection.EndedAt == null
                && version.PublishedAt <= now
                && row.Id == groupId
                && item.Kind == CurriculumResourceKind.VocabularyGroup
                && collection.Id == item.VocabularyCollectionId
                && collection.IsPublished
            select new
            {
                row.Title,
                row.Level,
                collection.Slug,
            }
        )
            .Distinct()
            .SingleOrDefaultAsync(ct)
            ?? throw Missing();
        var words = await collections.EntriesAsync(
            group.Slug,
            groupId,
            0,
            101,
            ct
        );
        if (words is not { Count: > 0 })
            throw Missing();
        if (words.Count > 100)
            throw Invalid("Nhóm từ vượt giới hạn 100 mục cho một phiên học.");
        return new(
            CurriculumVocabularyPrefix + groupId.ToString("D"),
            group.Title,
            group.Level.ToString(),
            words
        );
    }

    internal async Task<CatalogActivity> CurriculumVocabularyActivityAsync(
        Guid learner,
        StartInput input,
        CancellationToken ct
    )
    {
        if (
            !Guid.TryParseExact(
                input.ActivityId[CurriculumVocabularyPrefix.Length..],
                "D",
                out var groupId
            ) || input.Mode is not ("flash" or "meaning" or "spell")
        )
            throw Missing();
        var group = await CurriculumVocabularyAsync(learner, groupId, ct);
        var meanings = group
            .Words.Select(word => word.Meaning)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (input.Mode == "meaning" && meanings.Length < 2)
            throw Invalid("Nhóm này có thể học bằng thẻ hoặc gõ từ.");
        var items = group
            .Words.Select(word =>
            {
                var id = word.Id.ToString("D");
                return input.Mode switch
                {
                    "flash" => new StudyItem(
                        id,
                        "confirm",
                        word.DisplayTerm,
                        null,
                        null,
                        null,
                        word.DisplayTerm,
                        null,
                        word.Example,
                        null,
                        null,
                        false,
                        null,
                        word.Meaning,
                        word.Ipa,
                        true
                    ),
                    "meaning" => new StudyItem(
                        id,
                        "choice",
                        $"Chọn nghĩa của “{word.DisplayTerm}”",
                        meanings,
                        word.Meaning,
                        null,
                        word.DisplayTerm,
                        null,
                        null,
                        word.Example,
                        null,
                        false,
                        null,
                        null,
                        word.Ipa,
                        false
                    ),
                    _ => new StudyItem(
                        id,
                        "text",
                        $"Gõ từ tiếng Anh: {word.Meaning}",
                        null,
                        null,
                        [word.DisplayTerm],
                        null,
                        null,
                        null,
                        word.Example,
                        null,
                        false,
                        null,
                        null,
                        null,
                        false
                    ),
                };
            })
            .ToArray();
        return new(
            group.Id,
            group.Id,
            "Vocabulary",
            group.Title,
            group.Level,
            input.Mode,
            1,
            items
        );
    }

    internal static async Task<
        Dictionary<Guid, bool>
    > CompletedVocabularyGroupsAsync(
        StudyDbContext context,
        Guid learner,
        CancellationToken ct
    )
    {
        var payloads = await context
            .Database.SqlQuery<string>(
                $"""
                SELECT [Payload] AS [Value] FROM [academic].[Sessions]
                WHERE [LearnerId] = {learner} AND JSON_VALUE([Payload], '$.status') = N'Completed'
                    AND JSON_VALUE([Payload], '$.activity.completionKey') LIKE N'tu-vung/giao-trinh-%'
                """
            )
            .ToListAsync(ct);
        var groups = new Dictionary<Guid, bool>();
        foreach (
            var state in payloads
                .Select(Decode<StudySessionState>)
                .Where(s => !s.IsRetry)
        )
        {
            if (
                !Guid.TryParseExact(
                    state.Activity.CompletionKey[
                        CurriculumVocabularyPrefix.Length..
                    ],
                    "D",
                    out var id
                )
            )
                continue;
            groups[id] =
                groups.GetValueOrDefault(id)
                || state.Grade().Percent
                    >= ScoringPolicyVersion.DefaultThreshold;
        }
        return groups;
    }

    internal async Task<object?> CurriculumProgressAsync(
        Guid learner,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var selection = await curricula.ActiveSelectionAsync(learner, ct);
        if (selection is null)
            return null;
        var detail = await curricula.DetailAsync(
            learner,
            selection.CurriculumVersionId,
            now,
            ct
        );
        if (detail is null)
            return null;
        var items = detail
            .Chapters.SelectMany(chapter => chapter.Items)
            .ToArray();
        return new
        {
            detail.Version.Id,
            detail.Version.Title,
            total = items.Length,
            completed = items.Count(item => item.IsCompleted),
        };
    }
}
