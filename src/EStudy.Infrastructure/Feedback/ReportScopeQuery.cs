using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Persistence;

namespace EStudy.Infrastructure.Feedback;

internal static class ReportScopeQuery
{
    internal static IQueryable<ReportCase> ForModerator(
        StudyDbContext db,
        Guid moderatorId
    ) =>
        db.Set<ReportCase>()
            .Where(r =>
                db.Set<ReportModeratorScope>()
                    .Any(s =>
                        s.ModeratorId == moderatorId && s.CourseId == r.CourseId
                    )
                && r.ReporterId != moderatorId
                && !db.Set<EStudy.Domain.Identity.TeacherAccountLink>()
                    .Any(l =>
                        l.LearnerId == moderatorId
                        && l.TeacherId == r.ReporterId
                    )
                && !db.CourseVersions.Any(v =>
                    v.CourseId == r.CourseId
                    && (
                        v.AuthorId == moderatorId
                        || db.Set<EStudy.Domain.Identity.TeacherAccountLink>()
                            .Any(l =>
                                l.LearnerId == moderatorId
                                && l.TeacherId == v.AuthorId
                            )
                    )
                )
                && !db.CourseVersions.Any(v =>
                    v.CourseId == r.CourseId
                    && v.Contributors.Any(c =>
                        c.UserId == moderatorId
                        || db.Set<TeacherAccountLink>()
                            .Any(l =>
                                l.LearnerId == moderatorId
                                && l.TeacherId == c.UserId
                            )
                    )
                )
                && !db.Set<LearningRelationship>()
                    .Any(x =>
                        x.Id == r.RelationshipId
                        && (
                            x.LearnerId == moderatorId
                            || x.TeacherId == moderatorId
                            || db.Set<EStudy.Domain.Identity.TeacherAccountLink>()
                                .Any(l =>
                                    l.LearnerId == moderatorId
                                    && l.TeacherId == x.TeacherId
                                )
                        )
                    )
            );
}
