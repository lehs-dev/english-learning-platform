using EStudy.Domain.Content;

namespace EStudy.Application.Analytics.Administration;

public sealed class AdminCourseFilter : AdminRecordFilter
{
    public string? CourseStatus { get; }

    public AdminCourseFilter(
        string? query,
        string? status,
        DateOnly? start,
        DateOnly? end,
        string? sort,
        int page
    )
        : base(query, start, end, page)
    {
        if (!string.IsNullOrEmpty(status))
        {
            if (
                status is not ("Hidden" or "Superseded")
                && !Enum.IsDefined(typeof(PublicationStatus), status)
            )
                throw Invalid("Chọn trạng thái khóa hợp lệ.");
            CourseStatus = status;
        }
        Order = ParseOrder(sort, "Chọn thứ tự khóa hợp lệ.");
    }
}
