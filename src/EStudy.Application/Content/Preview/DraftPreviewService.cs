using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed class DraftPreviewService(IDraftPreviewReader reader)
{
    public async Task<DraftLessonPreviewDto> GetAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid revision,
        CancellationToken ct
    )
    {
        var lesson = await LoadAsync(actor, versionId, lessonId, revision, ct);
        return new(
            versionId,
            lessonId,
            revision,
            lesson.Title,
            lesson
                .Blocks.OrderBy(b => b.Position)
                .Select(ActivityResponseMapper.Encode)
                .ToArray()
        );
    }

    public async Task<DraftPreviewResultDto> SubmitAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid revision,
        Guid exerciseId,
        JsonElement answer,
        CancellationToken ct
    )
    {
        var lesson = await LoadAsync(actor, versionId, lessonId, revision, ct);
        var block = lesson.Blocks.SingleOrDefault(b =>
            b.Exercise?.Id == exerciseId
        )
            ?? throw new UseCaseException(
                404,
                "content.not_found",
                "Exercise not found."
            );
        if (ActivityResponseMapper.Encode(block).Error is not null)
            throw new UseCaseException(
                409,
                "content.unsupported_block",
                "Block không hợp lệ hoặc chưa được hỗ trợ."
            );
        if (answer.ValueKind != JsonValueKind.Object)
            throw new UseCaseException(
                400,
                "learning.invalid_answer",
                "Answer must be an object."
            );

        var exercise = block.Exercise!;
        try
        {
            var result = ExerciseEvaluator.Evaluate(
                exercise.EvaluatorVersion,
                block.Payload,
                exercise.AnswerJson,
                exercise.MaxPoints,
                answer.GetRawText()
            );
            var quiz =
                exercise.EvaluatorVersion == QuizExercise.Version
                    ? ExerciseEvaluator.ReviewQuiz(
                        block.Payload,
                        exercise.AnswerJson,
                        answer.GetRawText()
                    )
                    : null;
            return new(
                exerciseId,
                result.IsCorrect,
                result.EarnedPoints,
                exercise.MaxPoints,
                exercise.Feedback,
                QuizAnswerFeedback: quiz
            );
        }
        catch (DomainException ex)
        {
            if (ex.Code == "learning.invalid_answer")
                throw new UseCaseException(
                    400,
                    ex.Code,
                    "Câu trả lời không đúng schema."
                );
            throw new UseCaseException(
                409,
                "content.unsupported_block",
                "Block không hợp lệ hoặc chưa được hỗ trợ."
            );
        }
    }

    private async Task<Lesson> LoadAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid revision,
        CancellationToken ct
    )
    {
        if (!actor.Has(Permissions.Create))
            throw new UseCaseException(
                403,
                "access.denied",
                "Permission denied."
            );
        var course = await reader.FindAsync(versionId, ct);
        if (course is null || !await reader.CanAuthorAsync(course, actor, ct))
            throw new UseCaseException(
                404,
                "content.not_found",
                "Course not found."
            );
        if (course.Revision != revision)
            throw new UseCaseException(
                409,
                "content.stale_revision",
                "Refresh the course and retry."
            );
        if (
            course.Status
            is not (
                PublicationStatus.Draft
                or PublicationStatus.ChangesRequested
            )
        )
            throw new UseCaseException(
                409,
                "content.not_editable",
                "Only draft or returned versions can be previewed."
            );
        return course.Lessons.SingleOrDefault(l => l.Id == lessonId)
            ?? throw new UseCaseException(
                404,
                "content.not_found",
                "Lesson not found."
            );
    }
}
