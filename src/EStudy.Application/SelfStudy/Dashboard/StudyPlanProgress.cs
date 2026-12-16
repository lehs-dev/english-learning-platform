using EStudy.Application.Content;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Domain.SelfStudy;
using static EStudy.Domain.SelfStudy.StudyCalendar;

namespace EStudy.Application.SelfStudy;

public sealed record StudyPlanProgress(
    HashSet<string> Done,
    HashSet<string> TodayDone,
    IReadOnlyDictionary<string, decimal> Active,
    IReadOnlyList<StudyPlanItem> CourseTasks
)
{
    // Lessons are in enrollment, section and lesson order. Include all active
    // sessions, plus the first unstarted lesson in each enrollment.
    public static StudyPlanProgress Calculate(
        DateOnly today,
        IEnumerable<SelfStudySession> sessions,
        IReadOnlyCollection<StudyCompletionFact> completed,
        IEnumerable<CourseCompletionFact> courseTimes,
        IEnumerable<CoursePlanLesson> lessons
    )
    {
        var done = completed
            .Select(completion => completion.CompletionKey)
            .ToHashSet(StringComparer.Ordinal);
        var todayDone = completed
            .Where(completion => Day(completion.CompletedAt) == today)
            .Select(completion => completion.CompletionKey)
            .ToHashSet(StringComparer.Ordinal);
        var active = sessions
            .Where(session =>
                session.Status == "InProgress" && !session.IsRetry
            )
            .GroupBy(session => session.CompletionKey, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group =>
                    group.Min(session =>
                        1m - (decimal)session.Answers.Count / session.ItemCount
                    ),
                StringComparer.Ordinal
            );
        var lastCourseCompletions = courseTimes
            .GroupBy(session => (session.EnrollmentId, session.LessonId))
            .ToDictionary(
                group => group.Key,
                group => group.Max(session => session.CompletedAt)
            );
        var tasks = new List<StudyPlanItem>();
        var suggested = new HashSet<Guid>();
        foreach (var lesson in lessons)
        {
            var path =
                $"khoa-hoc/{lesson.CourseVersionId:D}/{lesson.LessonId:D}";
            var lessonKey = (lesson.EnrollmentId, lesson.LessonId);
            var taskKey =
                $"course-lesson:{lesson.EnrollmentId:D}:{lesson.LessonId:D}";
            var hasCompletion = lastCourseCompletions.TryGetValue(
                lessonKey,
                out var completedAt
            );
            if (hasCompletion && Day(completedAt) == today)
                todayDone.Add(taskKey);
            else if (lesson.OpenSessionId is Guid sessionId)
            {
                path += $"/{sessionId:D}";
                active[taskKey] =
                    lesson.Required == 0
                        ? 1m
                        : (decimal)lesson.Remaining / lesson.Required;
            }
            else if (hasCompletion || !suggested.Add(lesson.EnrollmentId))
                continue;
            tasks.Add(
                new StudyPlanItem(
                    "Bài trong khóa học",
                    lesson.Title,
                    path,
                    CoursePreview.DefaultLessonMinutes,
                    taskKey
                )
            );
        }
        return new(done, todayDone, active, tasks);
    }
}
