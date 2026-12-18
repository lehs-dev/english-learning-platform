namespace EStudy.Application.Classroom;

public sealed record ClassCard(
    long ClassId,
    string Title,
    string Description,
    byte MinLevel,
    byte MaxLevel,
    Guid TeacherId,
    string DisplayName,
    string? AvatarUrl,
    string TopicName,
    int Learners,
    int Lessons,
    int Lectures,
    int Videos,
    int Questions
);
