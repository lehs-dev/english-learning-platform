namespace EStudy.Application.Classroom;

public sealed record ClassProgress(
    long ClassId,
    IReadOnlyList<ClassLessonProgress> Lessons
)
{
    public int Total => Lessons.Count;
    public int Completed => Lessons.Count(l => l.FirstCompletedAt.HasValue);
    public decimal Percent =>
        Total == 0 ? 0 : Math.Round(100m * Completed / Total, 2);
    public ClassLessonProgress? Latest =>
        Lessons
            .Where(l => l.LastActivityAt.HasValue)
            .OrderByDescending(l => l.LastActivityAt)
            .ThenByDescending(l => l.LastAttemptId)
            .FirstOrDefault();
}
