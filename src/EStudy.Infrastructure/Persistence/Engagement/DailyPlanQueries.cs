using EStudy.Application.Engagement;
using EStudy.Domain.Content;
using EStudy.Domain.Curricula;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class DailyPlanQueries(StudyDbContext db, DailyPlanData data)
    : IDailyPlanQueries
{
    public Task<string?> ReadDueMeaningAsync(
        Guid learnerId,
        PlanCandidate target,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        (
            from item in data.Bank(learnerId)
            join entry in db.Set<VocabularyEntry>().AsNoTracking()
                on item.EntryId equals entry.Id
            where
                item.Id == target.TargetId
                && item.Revision == target.CycleRevision
                && !item.IsSuspended
                && entry.RetiredAt == null
                && item.DueAt <= now
            select entry.Meaning
        ).SingleOrDefaultAsync(ct);

    public Task<string?> ReadNewMeaningAsync(
        Guid entryId,
        CancellationToken ct
    ) =>
        AuthoredVocabulary
            .Active(db)
            .Where(entry => entry.Id == entryId)
            .Select(entry => entry.Meaning)
            .SingleOrDefaultAsync(ct);

    public async Task<PlanTaskFacts> LoadFactsAsync(
        DailyPlanState plan,
        PlanTask[] pending,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var targets = pending.Select(task => task.Target).ToArray();
        Guid[] Ids(PlanTaskKind kind) =>
            targets
                .Where(target => target.Kind == kind)
                .Select(target => target.TargetId)
                .Distinct()
                .ToArray();
        var assignmentIds = Ids(PlanTaskKind.Assignment);
        var reviewIds = Ids(PlanTaskKind.DueReview);
        var entryIds = Ids(PlanTaskKind.NewVocabulary);
        var lessonIds = targets
            .Select(target => target.LessonId)
            .OfType<Guid>()
            .Distinct()
            .ToArray();
        var versionIds = targets
            .Select(target => target.CourseVersionId)
            .OfType<Guid>()
            .Distinct()
            .ToArray();
        var itemIds = targets
            .Select(target => target.CurriculumItemId)
            .OfType<Guid>()
            .Distinct()
            .ToArray();

        var learnerId = plan.LearnerId;
        var assignments = TeacherAssignmentQueries
            .Own(db, learnerId)
            .Where(row => assignmentIds.Contains(row.Id));
        var relations = TeacherAssignmentQueries.Active(db);
        var bank = data.Bank(learnerId);
        var selected = data.SelectedItems(learnerId, now)
            .Where(item => itemIds.Contains(item.Id));
        return new PlanTaskFacts
        {
            AssignmentCompletions =
                assignmentIds.Length == 0
                    ? []
                    : await TeacherAssignmentQueries
                        .Facts(db, assignments)
                        .Where(row =>
                            row.CompletedAt >= plan.StartUtc
                            && row.CompletedAt < plan.EndUtc
                        )
                        .OrderBy(row => row.CompletedAt)
                        .ThenBy(row => row.SessionId)
                        .Select(row =>
                            ValueTuple.Create(
                                row.AssignmentId,
                                row.SessionId,
                                row.CompletedAt
                            )
                        )
                        .ToArrayAsync(ct),
            Assignments =
                assignmentIds.Length == 0
                    ? []
                    : await assignments
                        .Where(row =>
                            row.CancelledAt == null
                            && relations.Any(relation =>
                                relation.Id == row.RelationshipId
                            )
                        )
                        .ToArrayAsync(ct),
            Reviews =
                reviewIds.Length == 0
                    ? []
                    : await db.Set<VocabularyReviewLog>()
                        .AsNoTracking()
                        .Where(log =>
                            reviewIds.Contains(log.LearnerVocabularyId)
                            && log.ReviewedAt >= plan.StartUtc
                            && log.ReviewedAt < plan.EndUtc
                            && bank.Any(card =>
                                card.Id == log.LearnerVocabularyId
                            )
                        )
                        .Select(log =>
                            ValueTuple.Create(
                                log.Id,
                                log.LearnerVocabularyId,
                                log.PreviousRevision,
                                log.ReviewedAt
                            )
                        )
                        .ToArrayAsync(ct),
            Due =
                reviewIds.Length == 0
                    ? []
                    : await data.DueCards(learnerId, now)
                        .Where(card => reviewIds.Contains(card.Id))
                        .Select(card =>
                            ValueTuple.Create(card.Id, card.Revision)
                        )
                        .ToHashSetAsync(ct),
            Added =
                entryIds.Length == 0
                    ? []
                    : await bank.Where(card => entryIds.Contains(card.EntryId))
                        .Select(card =>
                            ValueTuple.Create(
                                card.Id,
                                card.EntryId,
                                card.AddedAt
                            )
                        )
                        .ToArrayAsync(ct),
            Completed =
                lessonIds.Length == 0
                    ? []
                    : await data.CompletedSessions(learnerId)
                        .Where(session =>
                            lessonIds.Contains(session.LessonId)
                            && versionIds.Contains(session.CourseVersionId)
                            && session.CompletedAt >= plan.StartUtc
                            && session.CompletedAt < plan.EndUtc
                        )
                        .OrderBy(session => session.CompletedAt)
                        .ThenBy(session => session.Id)
                        .Select(session =>
                            ValueTuple.Create(
                                session.Id,
                                session.CourseVersionId,
                                session.LessonId,
                                session.CompletedAt!.Value
                            )
                        )
                        .ToArrayAsync(ct),
            Open =
                lessonIds.Length == 0
                    ? []
                    : await data.OpenSessions(learnerId)
                        .Where(session =>
                            lessonIds.Contains(session.LessonId)
                            && versionIds.Contains(session.CourseVersionId)
                        )
                        .Select(session =>
                            ValueTuple.Create(
                                session.Id,
                                session.CourseVersionId,
                                session.LessonId,
                                session.EnrollmentId,
                                session.StartedAt
                            )
                        )
                        .ToArrayAsync(ct),
            Selected =
                itemIds.Length == 0 ? [] : await selected.ToArrayAsync(ct),
            Enrollments =
                versionIds.Length == 0
                    ? []
                    : await data.Owned(learnerId)
                        .Where(row => versionIds.Contains(row.CourseVersionId))
                        .ToArrayAsync(ct),
            Lessons =
                lessonIds.Length == 0
                    ? []
                    : await AvailableLessons(lessonIds, versionIds)
                        .ToArrayAsync(ct),
            Entries =
                entryIds.Length == 0
                    ? []
                    : await AvailableEntries(selected, entryIds)
                        .ToHashSetAsync(ct),
        };
    }

    private IQueryable<(
        Guid LessonId,
        Guid VersionId,
        bool Grammar,
        bool Current
    )> AvailableLessons(Guid[] lessonIds, Guid[] versionIds) =>
        from lesson in db.Set<Lesson>().AsNoTracking()
        join version in data.AvailableVersions
            on EF.Property<Guid>(lesson, "CourseVersionId") equals version.Id
        where lessonIds.Contains(lesson.Id) && versionIds.Contains(version.Id)
        select ValueTuple.Create(
            lesson.Id,
            version.Id,
            version.Topics.Any(topic => topic.Slug == "grammar"),
            db.Set<PublicationWindow>()
                .Any(window =>
                    window.CourseVersionId == version.Id
                    && window.EndedAt == null
                )
        );

    private IQueryable<(Guid ItemId, Guid EntryId)> AvailableEntries(
        IQueryable<CurriculumItem> selected,
        Guid[] entryIds
    ) =>
        from item in selected
        join groupRow in db.Set<VocabularyGroupRow>()
            on item.VocabularyGroupId equals (Guid?)groupRow.Id
        join collection in db.Set<VocabularyCollectionRow>()
            on groupRow.CollectionId equals collection.Id
        join membership in db.Set<VocabularyGroupEntryRow>()
            on groupRow.Id equals membership.GroupId
        join entry in AuthoredVocabulary.Active(db)
            on membership.EntryId equals entry.Id
        where
            entryIds.Contains(entry.Id)
            && item.VocabularyCollectionId == collection.Id
            && collection.IsPublished
            && entry.LanguageCode == "en"
        select ValueTuple.Create(item.Id, entry.Id);
}
