using EStudy.Application.Site;
using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Site;

public sealed class SiteQueries(StudyDbContext db) : ISiteQueries
{
    internal IQueryable<CourseVersion> PublishedCourses =>
        db
            .CourseVersions.AsNoTracking()
            .Where(course =>
                course.Status == PublicationStatus.Published
                && db.Set<PublicationWindow>()
                    .Any(window =>
                        window.CourseVersionId == course.Id
                        && window.EndedAt == null
                    )
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == course.Id)
            );

    public async Task<string> AnnouncementAsync(CancellationToken ct) =>
        await db.Set<SiteAnnouncementRow>()
            .AsNoTracking()
            .Where(row => row.Id == 1)
            .Select(row => row.Announcement)
            .SingleOrDefaultAsync(ct)
        ?? "";

    public async Task<object> TeacherDirectoryAsync(CancellationToken ct)
    {
        var rows = await (
            from course in PublishedCourses
            join account in db.AccountStates.AsNoTracking()
                on course.AuthorId equals account.UserId
            where account.AccountKind == "Teacher" && !account.IsSuspended
            orderby account.DisplayName, course.Title
            select new
            {
                TeacherId = account.UserId,
                Name = account.DisplayName,
                course.Id,
                course.Title,
                course.Level,
            }
        ).ToListAsync(ct);
        var teacherIds = rows.Select(row => row.TeacherId).Distinct().ToArray();
        var applications = await (
            from link in db.Set<TeacherAccountLink>().AsNoTracking()
            join application in db.Set<TeacherApplication>().AsNoTracking()
                on link.LearnerId equals application.ApplicantLearnerId
            where
                teacherIds.Contains(link.TeacherId)
                && application.Status == TeacherApplicationStatus.Approved
            orderby application.DecidedAt descending, application.Id
            select new
            {
                link.TeacherId,
                application.Form.Bio,
                application.Form.TeachingExperience,
                application.Form.QualificationSummary,
            }
        ).ToArrayAsync(ct);
        var applicantProfiles = applications
            .GroupBy(row => row.TeacherId)
            .ToDictionary(group => group.Key, group => group.First());
        var approvedProfiles = await (
            from profile in TeacherAccessQuery.VisibleProfiles(
                db,
                academicProfile: true
            )
            join snapshot in db.Set<TeacherProfileSnapshot>().AsNoTracking()
                on profile.ApprovedSnapshotId equals (Guid?)snapshot.Id
            where
                teacherIds.Contains(profile.TeacherId)
                && snapshot.Outcome == TeacherProfileStatus.Approved
            select new
            {
                profile.TeacherId,
                snapshot.DisplayName,
                snapshot.Introduction,
                snapshot.Specialties,
                snapshot.Experience,
                snapshot.Levels,
                snapshot.Qualifications,
                snapshot.ProfileId,
                snapshot.AvatarId,
            }
        ).ToDictionaryAsync(row => row.TeacherId, ct);
        var managedProfiles = (
            await db.Set<TeacherPublicProfile>()
                .AsNoTracking()
                .Where(profile => teacherIds.Contains(profile.TeacherId))
                .Select(profile => profile.TeacherId)
                .ToArrayAsync(ct)
        ).ToHashSet();
        return rows.GroupBy(row => (row.TeacherId, row.Name))
            .Select(group =>
            {
                var profile = approvedProfiles.GetValueOrDefault(
                    group.Key.TeacherId
                );
                var application =
                    profile is null
                    && managedProfiles.Contains(group.Key.TeacherId)
                        ? null
                        : applicantProfiles.GetValueOrDefault(
                            group.Key.TeacherId
                        );
                return new
                {
                    id = group.Key.TeacherId,
                    name = profile?.DisplayName ?? group.Key.Name,
                    introduction = profile?.Introduction ?? application?.Bio,
                    experience = profile?.Experience
                        ?? application?.TeachingExperience,
                    specialties = profile?.Specialties,
                    qualifications = profile?.Qualifications
                        ?? application?.QualificationSummary,
                    avatarUrl = profile?.AvatarId is null
                        ? null
                        : $"/api/v1/catalog/teachers/{profile.ProfileId:D}/avatar",
                    levels = profile?.Levels.Split(
                        '|',
                        StringSplitOptions.RemoveEmptyEntries
                    ) ?? [],
                    courses = group.Select(course => new
                    {
                        course.Id,
                        course.Title,
                        level = course.Level.ToString(),
                    }),
                };
            });
    }
}
