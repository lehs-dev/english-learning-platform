using EStudy.Application.Common;
using EStudy.Domain.Content;

namespace EStudy.Application.Analytics.Teaching;

public sealed record TeacherReportFilter(
    DateOnly First,
    DateOnly Last,
    Guid? CourseVersionId,
    Guid? LessonId,
    PublicationStatus? Status
)
{
    public DateTimeOffset Beginning => ReportCalendar.Midnight(First);
    public DateTimeOffset Until => ReportCalendar.Midnight(Last.AddDays(1));

    public static TeacherReportFilter Create(
        DateOnly? start,
        DateOnly? end,
        Guid? courseVersionId,
        Guid? lessonId,
        string? courseStatus,
        DateTimeOffset now
    )
    {
        var today = ReportCalendar.LocalDay(now);
        var last = end ?? today;
        if (last.Year is < 2000 or > 2100)
            throw Invalid("Chọn ngày kết thúc từ năm 2000 đến 2100.");
        var first = start ?? last.AddDays(-29);
        if (
            first.Year < 2000
            || first > last
            || last.DayNumber - first.DayNumber > 365
        )
            throw Invalid("Chọn khoảng ngày hợp lệ tối đa 366 ngày.");
        PublicationStatus? status = null;
        if (!string.IsNullOrEmpty(courseStatus))
        {
            if (!Enum.IsDefined(typeof(PublicationStatus), courseStatus))
                throw Invalid("Chọn trạng thái phiên bản khóa hợp lệ.");
            status = Enum.Parse<PublicationStatus>(courseStatus);
        }

        return new(first, last, courseVersionId, lessonId, status);
    }

    public Guid? ResolveVersion(ReportCourse[] courses, ReportLesson[] lessons)
    {
        if (
            CourseVersionId.HasValue
            && !courses.Any(course => course.Id == CourseVersionId)
        )
            throw Missing();
        if (LessonId is null)
            return CourseVersionId;
        var lesson = lessons.SingleOrDefault(lesson => lesson.Id == LessonId);
        if (
            lesson is null
            || CourseVersionId.HasValue && lesson.VersionId != CourseVersionId
        )
            throw Missing();
        return lesson.VersionId;
    }

    private static UseCaseException Invalid(string message) =>
        new(400, "academic.invalid", message);

    private static UseCaseException Missing() =>
        new(
            404,
            "academic.not_found",
            "Không tìm thấy nội dung hoặc phiên học."
        );
}
