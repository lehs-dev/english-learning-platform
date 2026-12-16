using EStudy.Application.Analytics.Administration;
using EStudy.Application.Analytics.Teaching;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Learning;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Analytics;

internal static class WorkspaceReportTests
{
    private static readonly DateOnly Day = new(2026, 12, 16);
    private static readonly DateTimeOffset Midnight = new(
        2026,
        12,
        15,
        17,
        0,
        0,
        TimeSpan.Zero
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Workspace reports",
            ("Only reviewers can read administration reports", () =>
                Sync(ReportAccess)
            ),
            (
                "Audit filters trim prefixes and clamp offsets within one local day",
                () => Sync(AuditWindow)
            ),
            (
                "Course and enrollment searches validate their own status and source",
                () => Sync(RecordFilters)
            ),
            (
                "Activity totals follow local midnight and include empty days",
                () => Sync(ActivityDays)
            ),
            (
                "A lesson scopes the report while graduation still requires the whole course",
                LessonReport
            )
        );

    private static void ReportAccess()
    {
        var actor = new Actor(
            Guid.NewGuid(),
            new HashSet<string> { Permissions.Create }
        );
        UseCaseError(403, "academic.admin_report_forbidden", () =>
            AdminReportAccess.Require(actor)
        );
        AdminReportAccess.Require(
            actor with
            {
                Permissions = new HashSet<string> { Permissions.Review },
            }
        );
    }

    private static void AuditWindow()
    {
        var target = Guid.NewGuid();
        var filter = new AdminAuditFilter("  Course. ", target, Day, 0);
        Equal("Course.", filter.ActionPrefix);
        Equal(target, filter.TargetId);
        Equal(Midnight, filter.From);
        Equal(Midnight.AddDays(1), filter.Until);
        Equal(0, filter.Offset);
        Equal(
            999 * 20,
            new AdminAuditFilter(null, null, null, int.MaxValue).Offset
        );
        UseCaseError(400, "academic.invalid", () =>
            new AdminAuditFilter(new string('a', 97), null, null, 1)
        );
        UseCaseError(400, "academic.invalid", () =>
            new AdminAuditFilter(null, null, new DateOnly(1999, 12, 31), 1)
        );
    }

    private static void RecordFilters()
    {
        var id = Guid.NewGuid();
        var course = new AdminCourseFilter(
            $" {id} ",
            "Hidden",
            Day,
            Day,
            "title",
            1
        );
        Equal(id, course.SearchId);
        Equal("Hidden", course.CourseStatus);
        Equal(Midnight, course.From);
        Equal(Midnight.AddDays(1), course.Until);
        Equal(AdminRecordOrder.Title, course.Order);
        var enrollment = new AdminEnrollmentFilter(
            " ",
            "Active",
            "SelfEnrollment",
            null,
            null,
            "earliest",
            1
        );
        Equal(null, enrollment.Search);
        Equal(EnrollmentStatus.Active, enrollment.EnrollmentStatus);
        Equal(EnrollmentSource.SelfEnrollment, enrollment.Source);
        Equal(AdminRecordOrder.Earliest, enrollment.Order);
        UseCaseError(400, "academic.invalid", () =>
            new AdminEnrollmentFilter(null, "Hidden", null, null, null, null, 1)
        );
        UseCaseError(400, "academic.invalid", () =>
            new AdminEnrollmentFilter(null, null, "1", null, null, null, 1)
        );
        UseCaseError(400, "academic.invalid", () =>
            new AdminCourseFilter(null, "1", null, null, null, 1)
        );
        UseCaseError(400, "academic.invalid", () =>
            new AdminCourseFilter(null, null, Day, Day.AddDays(-1), null, 1)
        );
        UseCaseError(400, "academic.invalid", () =>
            new AdminCourseFilter(null, null, null, null, "Title", 1)
        );
    }

    private static void ActivityDays()
    {
        var user = Guid.NewGuid();
        var events = new AdminActivityEvents(
            [(user, Midnight), (user, Midnight.AddHours(1))],
            [Midnight.AddTicks(-1), Midnight, Midnight.AddDays(7)],
            [Midnight.AddDays(1).AddTicks(-1)],
            [Midnight.AddDays(1)],
            [Midnight.AddDays(6)]
        );
        var days = events.Timeline(Day, 7);
        Equal(7, days.Length);
        Equal(new StudyActivityDay(Day, 2, 1, 1, 0, 0), days[0]);
        Equal(new StudyActivityDay(Day.AddDays(1), 0, 0, 0, 1, 0), days[1]);
        Equal(new StudyActivityDay(Day.AddDays(2), 0, 0, 0, 0, 0), days[2]);
        Equal(new StudyActivityDay(Day.AddDays(6), 0, 0, 0, 0, 1), days[6]);
    }

    private static async Task LessonReport()
    {
        var teacher = Guid.NewGuid();
        var course = new ReportCourse(
            Guid.NewGuid(),
            "English",
            1,
            "Published"
        );
        var other = new ReportCourse(Guid.NewGuid(), "Other", 1, "Published");
        var first = new ReportLesson(Guid.NewGuid(), "One", course.Id);
        var second = new ReportLesson(Guid.NewGuid(), "Two", course.Id);
        var graduated = Guid.NewGuid();
        var late = Guid.NewGuid();
        var reader = new InMemoryTeacherReport(
            [course, other],
            [
                first,
                second,
                new ReportLesson(Guid.NewGuid(), "Other", other.Id),
            ],
            new TeacherReportFacts(
                [Guid.NewGuid(), Guid.NewGuid()],
                new Dictionary<Guid, int> { { course.Id, 3 } },
                [
                    new(graduated, course.Id, first.Id, Midnight.AddDays(-1)),
                    new(graduated, course.Id, second.Id, Midnight),
                    new(late, course.Id, first.Id, Midnight),
                    new(late, course.Id, second.Id, Midnight.AddDays(1)),
                    new(Guid.NewGuid(), course.Id, second.Id, Midnight),
                ],
                new Dictionary<Guid, (int, int)> { { second.Id, (2, 1) } },
                new Dictionary<Guid, (int, decimal?)>
                {
                    { second.Id, (3, 75m) },
                },
                new Dictionary<Guid, int> { { second.Id, 2 } }
            )
        );
        var filter = TeacherReportFilter.Create(
            Day,
            Day,
            null,
            second.Id,
            "Published",
            Midnight
        );
        var result = await new TeacherReportService(reader).ReadAsync(
            teacher,
            filter,
            CancellationToken.None
        );
        Equal(teacher, reader.CatalogTeacher);
        Equal(teacher, reader.ReportTeacher);
        Equal(course.Id, reader.Filter?.CourseVersionId);
        Equal(2, result.Courses.Length);
        Equal(2, result.Enrollments);
        Equal(2, result.Learners);
        Equal(
            new CourseReportRow(
                course.Id,
                course.Title,
                1,
                course.Status,
                3,
                1
            ),
            result.CourseRows.Single()
        );
        Equal(
            new LessonReportRow(
                second.Id,
                second.Title,
                course.Id,
                2,
                1,
                3,
                3,
                75m,
                2
            ),
            result.Rows.Single()
        );
    }
}
