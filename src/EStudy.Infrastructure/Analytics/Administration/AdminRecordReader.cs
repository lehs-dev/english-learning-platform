using EStudy.Application.Analytics.Administration;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Analytics.Administration;

internal sealed class AdminRecordReader(StudyDbContext db) : IAdminRecordReader
{
    public Task<AdminRecordPage<AdminCourseRecord>> CoursesAsync(
        AdminCourseFilter filter,
        CancellationToken ct
    )
    {
        var query = AdminCourseRow.Query(db);
        if (filter.From is { } from)
            query = query.Where(course => course.RecordedAt >= from);
        if (filter.Until is { } until)
            query = query.Where(course => course.RecordedAt < until);
        if (filter.CourseStatus is { } status)
            query = query.Where(course => course.Status == status);
        if (filter.Search is { } search)
        {
            var id = filter.SearchId;
            query = query.Where(course =>
                course.Title.Contains(search)
                || (course.Author != null && course.Author.Contains(search))
                || course.Id == id
                || course.CourseId == id
                || course.AuthorId == id
            );
        }
        query = filter.Order switch
        {
            AdminRecordOrder.Earliest => query
                .OrderBy(course => course.RecordedAt == null)
                .ThenBy(course => course.RecordedAt)
                .ThenBy(course => course.Id),
            AdminRecordOrder.Title => query
                .OrderBy(course => course.Title)
                .ThenByDescending(course => course.Number)
                .ThenBy(course => course.Id),
            _ => query
                .OrderByDescending(course => course.RecordedAt)
                .ThenBy(course => course.Id),
        };
        return RecordPageAsync(
            query.Select(course => new AdminCourseRecord(
                course.Id,
                course.CourseId,
                course.AuthorId,
                course.Number,
                course.Title,
                course.Author,
                course.Level.ToString(),
                course.RecordedAt,
                course.DateKind,
                course.Status
            )),
            filter.Page,
            ct
        );
    }

    public Task<AdminRecordPage<AdminEnrollmentRecord>> EnrollmentsAsync(
        AdminEnrollmentFilter filter,
        CancellationToken ct
    )
    {
        var enrollments = db.Enrollments.AsNoTracking();
        if (filter.From is { } from)
            enrollments = enrollments.Where(row => row.EnrolledAt >= from);
        if (filter.Until is { } until)
            enrollments = enrollments.Where(row => row.EnrolledAt < until);
        if (filter.EnrollmentStatus is { } status)
            enrollments = enrollments.Where(row => row.Status == status);
        if (filter.Source is { } source)
            enrollments = enrollments.Where(row => row.Source == source);
        var query =
            from enrollment in enrollments
            join course in db.CourseVersions.AsNoTracking()
                on enrollment.CourseVersionId equals course.Id
            select new
            {
                enrollment.Id,
                LearnerId = enrollment.UserId,
                enrollment.CourseVersionId,
                course.CourseId,
                course.AuthorId,
                LearnerName = db
                    .AccountStates.Where(row => row.UserId == enrollment.UserId)
                    .Select(row => row.DisplayName)
                    .FirstOrDefault(),
                TeacherName = db
                    .AccountStates.Where(row => row.UserId == course.AuthorId)
                    .Select(row => row.DisplayName)
                    .FirstOrDefault(),
                CourseTitle = course.Title,
                enrollment.EnrolledAt,
                enrollment.Status,
                enrollment.Source,
            };
        if (filter.Search is { } search)
        {
            var id = filter.SearchId;
            query = query.Where(row =>
                row.CourseTitle.Contains(search)
                || (row.LearnerName != null && row.LearnerName.Contains(search))
                || (row.TeacherName != null && row.TeacherName.Contains(search))
                || row.Id == id
                || row.LearnerId == id
                || row.CourseId == id
                || row.CourseVersionId == id
                || row.AuthorId == id
            );
        }
        query = filter.Order switch
        {
            AdminRecordOrder.Earliest => query
                .OrderBy(row => row.EnrolledAt)
                .ThenBy(row => row.Id),
            AdminRecordOrder.Title => query
                .OrderBy(row => row.CourseTitle)
                .ThenBy(row => row.Id),
            _ => query
                .OrderByDescending(row => row.EnrolledAt)
                .ThenBy(row => row.Id),
        };
        return RecordPageAsync(
            query.Select(row => new AdminEnrollmentRecord(
                row.Id,
                row.LearnerId,
                row.CourseVersionId,
                row.CourseId,
                row.AuthorId,
                row.LearnerName,
                row.TeacherName,
                row.CourseTitle,
                row.EnrolledAt,
                row.Status.ToString(),
                row.Source.ToString()
            )),
            filter.Page,
            ct
        );
    }

    private static async Task<AdminRecordPage<T>> RecordPageAsync<T>(
        IQueryable<T> query,
        int page,
        CancellationToken ct
    )
    {
        const int pageSize = 20;
        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (total + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArrayAsync(ct);
        return new AdminRecordPage<T>(items, page, pageSize, total, totalPages);
    }
}
