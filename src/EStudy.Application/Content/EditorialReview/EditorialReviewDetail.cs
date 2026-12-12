namespace EStudy.Application.Content;

public sealed record EditorialReviewDetail(
    EditorialReviewItem Item,
    CourseDto Content,
    Guid? ReviewerId,
    Guid? ActivePublicationVersionId = null
);
