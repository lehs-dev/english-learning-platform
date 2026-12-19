namespace EStudy.Application.Classroom;

public sealed record ClassMaterialCounts(
    int Lessons,
    int Lectures,
    int Videos,
    int Questions
);
