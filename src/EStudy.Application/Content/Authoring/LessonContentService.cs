using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed class LessonContentService(CourseDraftMutationService drafts)
{
    public Task<CourseDto> AddInstructionBlockAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid revision,
        string text,
        CancellationToken ct,
        bool requiresAcknowledgment = false
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            c =>
                c.AddInstructionBlock(
                    lessonId,
                    text,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    requiresAcknowledgment
                ),
            ct
        );

    public Task<CourseDto> AddExerciseAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid revision,
        string type,
        string promptJson,
        string answerJson,
        string? feedback,
        int? maxPoints,
        bool? required,
        CancellationToken ct,
        string? hint = null,
        bool normalizeTypingAnswer = false
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            c =>
                c.AddExercise(
                    lessonId,
                    actor.AccountKind == "Teacher"
                        ? throw new UseCaseException(
                            400,
                            "content.use_question_bank",
                            "Hãy tạo trắc nghiệm từ ngân hàng câu hỏi."
                        )
                        : CourseInput.ParseExerciseType(type),
                    promptJson,
                    answerJson,
                    feedback,
                    maxPoints ?? 1,
                    required ?? true,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    hint,
                    normalizeTypingAnswer
                ),
            ct
        );

    public Task<CourseDto> AddQuizAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid revision,
        string prompt,
        string rubric,
        int questionCount,
        CancellationToken ct
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            course =>
                course.AddExercise(
                    lessonId,
                    ExerciseType.Quiz,
                    prompt,
                    rubric,
                    null,
                    questionCount,
                    false,
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid()
                ),
            ct
        );

    public Task<CourseDto> EditQuizAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid blockId,
        Guid revision,
        string prompt,
        string rubric,
        CancellationToken ct
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            course =>
                course.EditQuiz(
                    lessonId,
                    blockId,
                    prompt,
                    rubric,
                    Guid.NewGuid()
                ),
            ct
        );

    public Task<CourseDto> ReorderBlocksAsync(
        Actor actor,
        Guid id,
        Guid lessonId,
        Guid revision,
        IReadOnlyList<Guid> blockIds,
        CancellationToken ct
    ) =>
        drafts.EditAsync(
            actor,
            id,
            revision,
            course => course.ReorderBlocks(lessonId, blockIds, Guid.NewGuid()),
            ct,
            reorderCommit: true
        );
}
