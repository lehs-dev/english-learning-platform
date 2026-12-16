using EStudy.Domain.Learning;

namespace EStudy.Application.Analytics.Administration;

public sealed class AdminEnrollmentFilter : AdminRecordFilter
{
    public EnrollmentStatus? EnrollmentStatus { get; }
    public EnrollmentSource? Source { get; }

    public AdminEnrollmentFilter(
        string? query,
        string? status,
        string? source,
        DateOnly? start,
        DateOnly? end,
        string? sort,
        int page
    )
        : base(query, start, end, page)
    {
        EnrollmentStatus = ParseName<EnrollmentStatus>(
            status,
            "Chọn trạng thái ghi danh hợp lệ."
        );
        Source = ParseName<EnrollmentSource>(
            source,
            "Chọn nguồn ghi danh hợp lệ."
        );
        Order = ParseOrder(sort, "Chọn thứ tự ghi danh hợp lệ.");
    }

    private static T? ParseName<T>(string? name, string error)
        where T : struct, Enum
    {
        if (string.IsNullOrEmpty(name))
            return null;
        if (!Enum.IsDefined(typeof(T), name))
            throw Invalid(error);
        return Enum.Parse<T>(name);
    }
}
