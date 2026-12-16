using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed class CourseSubmissionService(
    CourseDraftMutationService drafts,
    IPrivilegedContentTransaction security,
    TimeProvider clock
)
{
    public Task<CourseDto> SubmitAsync(
        Actor actor,
        Guid id,
        Guid revision,
        CancellationToken ct,
        bool requireBankExercises = false
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current =>
                drafts.EditAuthorizedAsync(
                    current,
                    id,
                    revision,
                    Permissions.Create,
                    course =>
                    {
                        if (
                            requireBankExercises
                            && current.AccountKind == "Teacher"
                            && course
                                .Lessons.SelectMany(lesson => lesson.Blocks)
                                .Any(block =>
                                    block.Exercise is not null
                                    && block.SchemaVersion
                                        != QuizExercise.Version
                                )
                        )
                            throw new UseCaseException(
                                400,
                                "content.use_question_bank",
                                "Hãy thay bài tập cũ bằng trắc nghiệm từ ngân hàng câu hỏi trước khi gửi duyệt."
                            );
                        course.SubmitForReview(
                            Guid.NewGuid(),
                            Guid.NewGuid(),
                            clock.GetUtcNow(),
                            current.Id
                        );
                    },
                    ct,
                    validateMedia: true
                ),
            ct
        );
}
