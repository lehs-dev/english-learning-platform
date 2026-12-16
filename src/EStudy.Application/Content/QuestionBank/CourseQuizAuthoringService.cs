using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using static EStudy.Application.Content.QuestionBank.QuestionBankPolicy;

namespace EStudy.Application.Content.QuestionBank;

public sealed class CourseQuizAuthoringService(
    IQuizQuestionSource questionSource,
    ICourseRepository courses,
    LessonContentService lessonContent
) : ICourseQuizAuthoring
{
    private static readonly JsonSerializerOptions Json = new(
        JsonSerializerDefaults.Web
    );

    public async Task<CourseDto> SaveQuizAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid? blockId,
        SaveQuizRequest request,
        CancellationToken ct
    )
    {
        RequireAuthor(actor);
        var title = Required(request.Title, 160);
        if (
            request.QuestionIds
                is not {
                    Length: >= 1 and <= QuizExercise.MaxQuestions
                } questionIds
            || questionIds.Distinct().Count() != questionIds.Length
            || questionIds.Contains(Guid.Empty)
        )
            throw Invalid("Chọn các câu hỏi khác nhau cho Quiz.");
        var existingQuiz = blockId is Guid existingBlock
            ? await ReadDraftQuizAsync(
                actor,
                versionId,
                lessonId,
                existingBlock,
                request.Revision,
                ct
            )
            : null;
        var retainedQuestions = existingQuiz?.Prompt.Questions.ToDictionary(
            question => question.Id,
            StringComparer.Ordinal
        ) ?? [];
        var refreshIds = request.RefreshQuestionIds ?? [];
        if (
            refreshIds.Length > questionIds.Length
            || refreshIds.Distinct().Count() != refreshIds.Length
            || refreshIds.Any(id =>
                !questionIds.Contains(id)
                || !retainedQuestions.ContainsKey(id.ToString("N"))
            )
        )
            throw Invalid("Chỉ có thể cập nhật các câu hỏi đã có trong Quiz.");
        var sourceIds = questionIds
            .Where(id =>
                !retainedQuestions.ContainsKey(id.ToString("N"))
                || refreshIds.Contains(id)
            )
            .ToArray();
        var availableQuestions = await questionSource.FindActiveOwnedAsync(
            actor.Id,
            sourceIds,
            ct
        );
        if (availableQuestions.Count != sourceIds.Length)
            throw Missing();
        var questions = new List<QuizQuestion>();
        var answerKeys = new List<QuizKey>();
        foreach (var id in questionIds)
        {
            var questionId = id.ToString("N");
            if (!availableQuestions.TryGetValue(id, out var sourceQuestion))
            {
                var question = retainedQuestions[questionId];
                questions.Add(question);
                answerKeys.Add(existingQuiz!.AnswerFor(question));
                continue;
            }
            var optionTexts = sourceQuestion.Options;
            if (!CanUseInQuiz(sourceQuestion))
                throw Invalid(
                    "Chọn câu hỏi văn bản có trình độ A1–C1 và bốn lựa chọn khi thêm vào trắc nghiệm."
                );
            var options = optionTexts
                .Select(
                    (text, index) =>
                        new QuizOption($"{questionId}-{index}", text)
                )
                .ToArray();
            questions.Add(new(questionId, sourceQuestion.Prompt, options));
            answerKeys.Add(
                new(
                    questionId,
                    options[sourceQuestion.CorrectIndex].Id,
                    sourceQuestion.Explanation
                )
            );
        }
        var prompt = JsonSerializer.Serialize(
            new QuizPrompt(title, questions.ToArray()),
            Json
        );
        var rubric = JsonSerializer.Serialize(
            new QuizRubric(answerKeys.ToArray()),
            Json
        );
        return blockId is Guid block
            ? await lessonContent.EditQuizAsync(
                actor,
                versionId,
                lessonId,
                block,
                request.Revision,
                prompt,
                rubric,
                ct
            )
            : await lessonContent.AddQuizAsync(
                actor,
                versionId,
                lessonId,
                request.Revision,
                prompt,
                rubric,
                questionIds.Length,
                ct
            );
    }

    private async Task<QuizExercise> ReadDraftQuizAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid blockId,
        Guid revision,
        CancellationToken ct
    )
    {
        var version = await courses.FindAsync(versionId, ct);
        if (
            version is null
            || !await courses.CanAuthorAsync(version, actor, ct)
        )
            throw Missing();
        if (
            version.Revision != revision
            || version.Status
                is not (
                    PublicationStatus.Draft
                    or PublicationStatus.ChangesRequested
                )
        )
            throw new UseCaseException(
                409,
                "content.stale_revision",
                "Chỉ sửa được bản nháp hiện tại. Hãy tải lại khóa học."
            );
        try
        {
            return version.ReadQuiz(lessonId, blockId);
        }
        catch (EStudy.Domain.Common.DomainException error)
            when (error.Code == "content.not_found")
        {
            throw Missing();
        }
    }
}
