namespace EStudy.Application.Analytics.Teaching;

public sealed class TeacherReportService(ITeacherReportReader reader)
{
    public async Task<TeacherReport> ReadAsync(
        Guid teacher,
        TeacherReportFilter filter,
        CancellationToken ct
    )
    {
        var (courses, lessons) = await reader.CatalogAsync(teacher, ct);
        var selectedVersion = filter.ResolveVersion(courses, lessons);
        var scope = filter with { CourseVersionId = selectedVersion };
        var facts = await reader.ReadAsync(teacher, scope, ct);
        return Project(scope, courses, lessons, facts);
    }

    private static TeacherReport Project(
        TeacherReportFilter filter,
        ReportCourse[] courses,
        ReportLesson[] lessons,
        TeacherReportFacts facts
    )
    {
        var selectedVersion = filter.CourseVersionId;
        var status = filter.Status;
        var selectedCourses = courses
            .Where(course =>
                (!selectedVersion.HasValue || course.Id == selectedVersion)
                && (
                    !status.HasValue || course.Status == status.Value.ToString()
                )
            )
            .ToArray();
        var selectedCourseIds = selectedCourses
            .Select(course => course.Id)
            .ToHashSet();
        var selectedLessons = lessons.Where(lesson =>
            selectedCourseIds.Contains(lesson.VersionId)
        );

        var graduated = GraduatesByCourse(
            filter,
            lessons,
            facts.FirstCompletions
        );
        return new TeacherReport(
            First: filter.First,
            Last: filter.Last,
            Courses: courses,
            Lessons: lessons,
            Enrollments: facts.EnrolledLearners.Length,
            Learners: facts.EnrolledLearners.Distinct().Count(),
            CourseRows: selectedCourses.Select(course => new CourseReportRow(
                course.Id,
                course.Title,
                course.Number,
                course.Status,
                facts.EligibleByCourse.GetValueOrDefault(course.Id),
                graduated.GetValueOrDefault(course.Id)
            )),
            Rows: selectedLessons
                .Where(lesson =>
                    filter.LessonId is null || lesson.Id == filter.LessonId
                )
                .Select(lesson => LessonRow(lesson, facts))
        );
    }

    private static Dictionary<Guid, int> GraduatesByCourse(
        TeacherReportFilter filter,
        ReportLesson[] lessons,
        LessonCompletion[] firstCompletions
    )
    {
        var lessonCounts = lessons.CountBy(row => row.VersionId).ToDictionary();
        return firstCompletions
            .GroupBy(row => (row.EnrollmentId, row.CourseVersionId))
            .Where(group =>
                group.Count()
                == lessonCounts.GetValueOrDefault(group.Key.CourseVersionId)
            )
            .Where(group =>
                LessonCompletion.CourseCompletedAt(
                    group,
                    lessonCounts.GetValueOrDefault(group.Key.CourseVersionId)
                )
                    is { } date
                && date >= filter.Beginning
                && date < filter.Until
            )
            .CountBy(group => group.Key.CourseVersionId)
            .ToDictionary();
    }

    private static LessonReportRow LessonRow(
        ReportLesson lesson,
        TeacherReportFacts facts
    )
    {
        var completion = facts.Completions.GetValueOrDefault(lesson.Id);
        var quiz = facts.Quizzes.GetValueOrDefault(lesson.Id);
        return new(
            lesson.Id,
            lesson.Title,
            lesson.VersionId,
            completion.Completed,
            completion.Passed,
            facts.EligibleByCourse.GetValueOrDefault(lesson.VersionId),
            quiz.Attempts,
            quiz.Average,
            facts.Unanswered.GetValueOrDefault(lesson.Id)
        );
    }
}
