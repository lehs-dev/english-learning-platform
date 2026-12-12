namespace EStudy.Application.Governance;

public sealed record CourseFeedbackView(
    Guid CourseId,
    bool CanReview,
    OwnCourseReviewDto? Review,
    RatingAggregate Rating
);
