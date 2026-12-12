namespace EStudy.Application.Identity;

public sealed record TeacherProfilePage<T>(
    IReadOnlyList<T> Items,
    int Page,
    int Total,
    int PageSize
);
