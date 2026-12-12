namespace EStudy.Domain.Engagement;

[System.Text.Json.Serialization.JsonConverter(
    typeof(System.Text.Json.Serialization.JsonStringEnumConverter<PlanTaskKind>)
)]
public enum PlanTaskKind
{
    Resume,
    Assignment,
    DueReview,
    CurriculumLesson,
    EnrollmentLesson,
    NewVocabulary,
}
