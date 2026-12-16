using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

internal static class FeedbackResponseMapper
{
    internal static OwnCourseRatingResponse ReviewDto(LearnerCourseReview r) =>
        new(r.Id, r.CourseId, r.Rating, r.Body, r.Revision, r.UpdatedAt);

    internal static ReportReceipt Receipt(ReportCase r) =>
        new(
            r.Id,
            r.Kind.ToString(),
            r.CourseId,
            r.Stage.ToString(),
            r.Revision,
            r.CreatedAt,
            r.ResolvedAt
        );

    internal static ModerationItem Item(ReportCase r, Guid actor) =>
        new(
            r.Id,
            r.Kind.ToString(),
            r.CourseId,
            r.Stage.ToString(),
            r.AssigneeId == actor,
            r.Revision,
            r.CreatedAt,
            r.ResolvedAt
        );
}
