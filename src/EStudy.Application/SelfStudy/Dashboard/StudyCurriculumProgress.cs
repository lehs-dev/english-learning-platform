namespace EStudy.Application.SelfStudy;

public sealed record StudyCurriculumProgress(
    Guid Id,
    string Title,
    int Total,
    int Completed
);
