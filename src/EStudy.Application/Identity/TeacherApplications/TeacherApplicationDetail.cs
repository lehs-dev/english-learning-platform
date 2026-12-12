namespace EStudy.Application.Identity;

public sealed record TeacherApplicationDetail(
    Guid AccountId,
    TeacherApplicationDto Application
);
