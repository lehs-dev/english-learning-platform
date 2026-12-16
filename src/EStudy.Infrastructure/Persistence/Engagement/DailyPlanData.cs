using EStudy.Domain.Content;
using EStudy.Domain.Curricula;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class DailyPlanData(StudyDbContext db)
{
    internal IQueryable<Enrollment> Owned(Guid learnerId) =>
        db.Enrollments.AsNoTracking().Where(e => e.UserId == learnerId);

    internal IQueryable<CourseVersion> AvailableVersions =>
        db
            .CourseVersions.AsNoTracking()
            .Where(v =>
                v.Status == PublicationStatus.Published
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(b => b.CourseVersionId == v.Id)
            );

    internal IQueryable<Session> OwnedSessions(Guid learnerId) =>
        db
            .Sessions.AsNoTracking()
            .Where(s =>
                Owned(learnerId)
                    .Any(e =>
                        e.Id == s.EnrollmentId
                        && e.CourseVersionId == s.CourseVersionId
                    )
            );

    internal IQueryable<Session> OpenSessions(Guid learnerId) =>
        OwnedSessions(learnerId)
            .Where(s =>
                s.EndedAt == null
                && (
                    s.Status == SessionStatus.Active
                    || s.Status == SessionStatus.Paused
                )
                && Owned(learnerId)
                    .Any(e =>
                        e.Id == s.EnrollmentId
                        && e.Status != EnrollmentStatus.Withdrawn
                    )
                && AvailableVersions.Any(v => v.Id == s.CourseVersionId)
            );

    internal IQueryable<LearnerVocabulary> Bank(Guid learnerId) =>
        db.Set<LearnerVocabulary>()
            .AsNoTracking()
            .Where(v => v.UserId == learnerId);

    internal IQueryable<LearnerVocabulary> DueCards(
        Guid learnerId,
        DateTimeOffset now
    ) =>
        Bank(learnerId)
            .Where(card =>
                !card.IsSuspended
                && card.DueAt <= now
                && db.Set<VocabularyEntry>()
                    .Any(entry =>
                        entry.Id == card.EntryId && entry.RetiredAt == null
                    )
            );

    internal IQueryable<CurriculumItem> SelectedItems(
        Guid learnerId,
        DateTimeOffset now
    ) =>
        db.Set<CurriculumItem>()
            .AsNoTracking()
            .Where(i =>
                db.Set<LearnerPathSelection>()
                    .Any(s =>
                        s.LearnerId == learnerId
                        && s.EndedAt == null
                        && s.CurriculumVersionId == i.CurriculumVersionId
                    )
                && db.Set<CurriculumVersion>()
                    .Any(v =>
                        v.Id == i.CurriculumVersionId && v.PublishedAt <= now
                    )
            );

    internal IQueryable<Session> CompletedSessions(Guid learnerId) =>
        OwnedSessions(learnerId)
            .Where(s =>
                s.Status == SessionStatus.Completed && s.Completion != null
            );
}
