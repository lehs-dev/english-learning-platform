namespace EStudy.Application.Content;

public sealed record AdminReviewDetail(
    AdminReviewQueueItem Item,
    CourseDto Content,
    Guid? ReviewerId,
    Guid? ActivePublicationVersionId = null
);
