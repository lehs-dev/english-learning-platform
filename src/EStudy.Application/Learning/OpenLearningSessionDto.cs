namespace EStudy.Application.Learning;

public sealed record OpenLearningSessionDto(
    Guid SessionId,
    string LessonTitle,
    string Status
);
