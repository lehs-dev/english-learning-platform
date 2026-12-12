namespace EStudy.Application.Learning;

public sealed record TransferChoice(
    Guid Id,
    string TeacherName,
    string CourseTitle,
    Guid CourseVersionId,
    Guid Revision,
    bool HasSeat
);
