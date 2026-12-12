using EStudy.Application.Learning;
using EStudy.Application.Retention;
using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Domain.Curricula;
using EStudy.Domain.Learning;
using EStudy.Domain.SelfStudy;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
using EStudy.Infrastructure.SelfStudy.Persistence;
using Microsoft.EntityFrameworkCore;
using static EStudy.Application.SelfStudy.SelfStudyErrors;
using static EStudy.Infrastructure.SelfStudy.Persistence.StudySessionStorage;

namespace EStudy.Infrastructure.SelfStudy.Curricula;

public sealed class CurriculumStudyQueries(
    StudyDbContext db,
    ICurriculumQueries curricula,
    IVocabularyCollectionQueries collections,
    TimeProvider clock
) : ICurriculumStudyQueries
{
    public async Task<CurriculumVocabularyResponse> CurriculumVocabularyAsync(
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
            CurriculumVocabularyActivityFactory.ActivityPrefix
                + groupId.ToString("D"),
            group.Title,
            group.Level.ToString(),
            words
        );
    }

    internal async Task<StudyActivityDefinition> CurriculumVocabularyActivityAsync(
        Guid learnerId,
        StartStudySessionRequest request,
        CancellationToken ct
    )
    {
        var groupId = CurriculumVocabularyActivityFactory.ParseGroupId(request);
        var group = await CurriculumVocabularyAsync(learnerId, groupId, ct);
        return CurriculumVocabularyActivityFactory.Create(group, request.Mode);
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
                .Select(Decode<SelfStudySession>)
                .Where(s => !s.IsRetry)
        )
        {
            if (
                !Guid.TryParseExact(
                    state.Activity.CompletionKey[
                        CurriculumVocabularyActivityFactory
                            .ActivityPrefix
                            .Length..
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
