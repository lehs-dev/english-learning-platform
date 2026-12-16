namespace EStudy.Application.Analytics.Teaching;

public sealed record TeacherReport(
    DateOnly First,
    DateOnly Last,
    ReportCourse[] Courses,
    ReportLesson[] Lessons,
    int Enrollments,
    int Learners,
    IEnumerable<CourseReportRow> CourseRows,
    IEnumerable<LessonReportRow> Rows
);
