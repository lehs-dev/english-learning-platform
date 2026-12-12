namespace EStudy.Application.Identity;

public sealed record TeacherApplicationView(
    Guid AccountId,
    TeacherApplicationDto? Application
);
