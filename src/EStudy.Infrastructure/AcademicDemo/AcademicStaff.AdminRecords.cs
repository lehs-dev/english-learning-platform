using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicStaff
{
    private IQueryable<AdminCourseRow> AdminCourses =>
        from course in db.CourseVersions.AsNoTracking()
        let active = db.Set<PublicationWindow>().Any(window => window.CourseVersionId == course.Id && window.EndedAt == null)
        let blocked = db.Set<CourseVersionAccessBlock>().Any(block => block.CourseVersionId == course.Id)
        let submittedAt = course.ReviewRequests.Min(round => (DateTimeOffset?)round.SubmittedAt)
        select new AdminCourseRow
        {
            Id = course.Id,
            CourseId = course.CourseId,
            Title = course.Title,
            Number = course.Number,
            AuthorId = course.AuthorId,
            Level = course.Level,
            Author = db.AccountStates.Where(row => row.UserId == course.AuthorId).Select(row => row.DisplayName).FirstOrDefault(),
            RecordedAt = course.CreatedAt ?? submittedAt ?? course.PublishedAt,
            DateKind = course.CreatedAt.HasValue ? "Created" : submittedAt.HasValue ? "Submitted" :
                course.PublishedAt.HasValue ? "Published" : "Unknown",
            Status = blocked ? "Hidden" : course.ArchivedAt.HasValue ? "Archived" :
                course.Status == PublicationStatus.Published && !active ? "Superseded" : course.Status.ToString()
        };

    private sealed class AdminCourseRow
    {
        public Guid Id { get; init; }
        public Guid CourseId { get; init; }
        public Guid AuthorId { get; init; }
        public int Number { get; init; }
        public string Title { get; init; } = "";
        public string? Author { get; init; }
        public ProficiencyLevel Level { get; init; }
        public DateTimeOffset? RecordedAt { get; init; }
        public string DateKind { get; init; } = "";
        public string Status { get; init; } = "";
    }

    public async Task<object> AdminCourseRecordsAsync(string? q, string? status, DateOnly? start, DateOnly? end,
        string? sort, int page, CancellationToken ct)
    {
        var (from, until, search) = ParseRecordsFilter(start, end, q);
        if (!string.IsNullOrEmpty(status) && status is not ("Hidden" or "Superseded") &&
            !Enum.GetNames<PublicationStatus>().Contains(status, StringComparer.Ordinal))
            throw AcademicStudy.Invalid("Chọn trạng thái khóa hợp lệ.");
        var query = AdminCourses;
        if (from.HasValue)
            query = query.Where(course => course.RecordedAt >= from);
        if (until.HasValue)
            query = query.Where(course => course.RecordedAt < until);
        if (!string.IsNullOrEmpty(status))
            query = query.Where(course => course.Status == status);
        if (search is not null)
        {
            var id = Guid.TryParse(search, out var parsed) ? parsed : (Guid?)null;
            query = query.Where(course => course.Title.Contains(search) || (course.Author != null && course.Author.Contains(search)) ||
                course.Id == id || course.CourseId == id || course.AuthorId == id);
        }
        query = sort switch
        {
            "earliest" => query.OrderBy(course => course.RecordedAt == null).ThenBy(course => course.RecordedAt).ThenBy(course => course.Id),
            "title" => query.OrderBy(course => course.Title).ThenByDescending(course => course.Number).ThenBy(course => course.Id),
            null or "" or "latest" => query.OrderByDescending(course => course.RecordedAt).ThenBy(course => course.Id),
            _ => throw AcademicStudy.Invalid("Chọn thứ tự khóa hợp lệ.")
        };
        return await RecordPageAsync(query.Select(course => new
        {
            course.Id,
            course.CourseId,
            course.AuthorId,
            course.Number,
            course.Title,
            course.Author,
            level = course.Level.ToString(),
            course.RecordedAt,
            course.DateKind,
            course.Status
        }), page, ct);
    }

    public async Task<object> AdminEnrollmentRecordsAsync(string? q, string? status, string? source, DateOnly? start, DateOnly? end,
        string? sort, int page, CancellationToken ct)
    {
        var (from, until, search) = ParseRecordsFilter(start, end, q);
        var enrollments = db.Enrollments.AsNoTracking();
        if (from.HasValue)
            enrollments = enrollments.Where(row => row.EnrolledAt >= from);
        if (until.HasValue)
            enrollments = enrollments.Where(row => row.EnrolledAt < until);
        if (!string.IsNullOrEmpty(status))
        {
            if (!Enum.GetNames<EnrollmentStatus>().Contains(status, StringComparer.Ordinal))
                throw AcademicStudy.Invalid("Chọn trạng thái ghi danh hợp lệ.");
            var selected = Enum.Parse<EnrollmentStatus>(status);
            enrollments = enrollments.Where(row => row.Status == selected);
        }
        if (!string.IsNullOrEmpty(source))
        {
            if (!Enum.GetNames<EnrollmentSource>().Contains(source, StringComparer.Ordinal))
                throw AcademicStudy.Invalid("Chọn nguồn ghi danh hợp lệ.");
            var selected = Enum.Parse<EnrollmentSource>(source);
            enrollments = enrollments.Where(row => row.Source == selected);
        }
        var query = from enrollment in enrollments
                    join course in db.CourseVersions.AsNoTracking() on enrollment.CourseVersionId equals course.Id
                    select new
                    {
                        enrollment.Id,
                        learnerId = enrollment.UserId,
                        enrollment.CourseVersionId,
                        course.CourseId,
                        course.AuthorId,
                        name = db.AccountStates.Where(row => row.UserId == enrollment.UserId).Select(row => row.DisplayName).FirstOrDefault(),
                        teacher = db.AccountStates.Where(row => row.UserId == course.AuthorId).Select(row => row.DisplayName).FirstOrDefault(),
                        course = course.Title,
                        enrollment.EnrolledAt,
                        enrollment.Status,
                        enrollment.Source
                    };
        if (search is not null)
        {
            var id = Guid.TryParse(search, out var parsed) ? parsed : (Guid?)null;
            query = query.Where(row => row.course.Contains(search) || (row.name != null && row.name.Contains(search)) ||
                (row.teacher != null && row.teacher.Contains(search)) || row.Id == id || row.learnerId == id ||
                row.CourseId == id || row.CourseVersionId == id || row.AuthorId == id);
        }
        query = sort switch
        {
            "earliest" => query.OrderBy(row => row.EnrolledAt).ThenBy(row => row.Id),
            "title" => query.OrderBy(row => row.course).ThenBy(row => row.Id),
            null or "" or "latest" => query.OrderByDescending(row => row.EnrolledAt).ThenBy(row => row.Id),
            _ => throw AcademicStudy.Invalid("Chọn thứ tự ghi danh hợp lệ.")
        };
        return await RecordPageAsync(query.Select(row => new
        {
            row.Id,
            row.learnerId,
            row.CourseVersionId,
            row.CourseId,
            row.AuthorId,
            row.name,
            row.teacher,
            row.course,
            row.EnrolledAt,
            status = row.Status.ToString(),
            source = row.Source.ToString()
        }), page, ct);
    }

    private static (DateTimeOffset? From, DateTimeOffset? Until, string? Search) ParseRecordsFilter(DateOnly? start, DateOnly? end, string? q)
    {
        if (start?.Year is < 2000 or > 2100 || end?.Year is < 2000 or > 2100 || start > end)
            throw AcademicStudy.Invalid("Chọn khoảng ngày hợp lệ từ năm 2000 đến 2100.");
        var search = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        if (search?.Length > 160)
            throw AcademicStudy.Invalid("Từ khóa tối đa 160 ký tự.");
        static DateTimeOffset LocalMidnight(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(7));
        return (start.HasValue ? LocalMidnight(start.Value) : null, end.HasValue ? LocalMidnight(end.Value.AddDays(1)) : null, search);
    }

    private static async Task<object> RecordPageAsync<T>(IQueryable<T> query, int page, CancellationToken ct)
    {
        const int pageSize = 20;
        var total = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (total + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToArrayAsync(ct);
        return new
        {
            items,
            page,
            pageSize,
            total,
            totalPages
        };
    }
}
