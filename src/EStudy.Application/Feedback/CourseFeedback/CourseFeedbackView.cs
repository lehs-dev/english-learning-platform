namespace EStudy.Application.Feedback;

public sealed record CourseFeedbackView(
    Guid CourseId,
    bool CanReview,
    OwnCourseRatingResponse? Review,
    RatingAggregate Rating
);
