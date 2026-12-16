namespace EStudy.Application.Analytics.Administration;

public sealed record AdminActivityEvents(
    (Guid UserId, DateTimeOffset EnrolledAt)[] Enrollments,
    DateTimeOffset[] SelfStudyCompletions,
    DateTimeOffset[] GuidedCompletions,
    DateTimeOffset[] QuizAttempts,
    DateTimeOffset[] DiscussionReports
)
{
    public StudyActivityDay[] Timeline(DateOnly first, int days)
    {
        var enrollments = Enrollments.ToLookup(row =>
            ReportCalendar.LocalDay(row.EnrolledAt)
        );
        var selfStudy = SelfStudyCompletions.ToLookup(ReportCalendar.LocalDay);
        var guided = GuidedCompletions.ToLookup(ReportCalendar.LocalDay);
        var quizzes = QuizAttempts.ToLookup(ReportCalendar.LocalDay);
        var reports = DiscussionReports.ToLookup(ReportCalendar.LocalDay);
        return Enumerable
            .Range(0, days)
            .Select(first.AddDays)
            .Select(day => new StudyActivityDay(
                day,
                enrollments[day].Count(),
                selfStudy[day].Count(),
                guided[day].Count(),
                quizzes[day].Count(),
                reports[day].Count()
            ))
            .ToArray();
    }
}
