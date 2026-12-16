using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using static EStudy.Application.Content.QuestionBank.QuestionBankPolicy;

namespace EStudy.Application.Content.QuestionBank;

public sealed class QuestionBankCommandService(
    IQuestionBankPersistence persistence,
    IPrivilegedContentTransaction security,
    TimeProvider clock
) : IQuestionBankCommands
{
    public Task<QuestionBankQuestionResponse> SaveAsync(
        Actor actor,
        Guid? id,
        SaveQuestionRequest request,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current => SaveCoreAsync(current, id, request, ct),
            ct
        );

    private async Task<QuestionBankQuestionResponse> SaveCoreAsync(
        Actor actor,
        Guid? id,
        SaveQuestionRequest request,
        CancellationToken ct
    )
    {
        var question = id is Guid key
            ? await FindOwnedAsync(actor, key, ct)
            : null;
        RequireAuthor(actor);
        if (
            question is not null
            && (
                question.Revision != request.Revision
                || question.ArchivedAt.HasValue
            )
        )
            throw Conflict();
        if (
            !string.IsNullOrWhiteSpace(request.Passage)
            || request.AudioAssetId.HasValue
        )
            throw Invalid(
                "Đưa ngữ cảnh vào nội dung câu hỏi. Hãy gắn âm thanh vào bài học."
            );
        var options = request
            .Options?.Select(option => option?.Trim())
            .ToArray();
        if (
            !HasFourOptions(options)
            || request.CorrectIndex is not (>= 0 and <= 3)
        )
            throw Invalid(
                "Nhập đúng bốn lựa chọn khác nhau và chọn một đáp án đúng."
            );
        var level = RequiredLevel(request.Level ?? question?.Level);
        var explanation = request.Explanation?.Trim();
        if (explanation is { Length: > 2000 })
            throw Invalid("Giải thích đáp án được nhập tối đa 2000 ký tự.");
        var expectedRevision = question?.Revision;
        question ??= new() { Id = Guid.NewGuid(), TeacherId = actor.Id };
        question.Prompt = Required(request.Prompt, 2000);
        question.Level = level;
        question.Options = options!.Select(option => option!).ToArray();
        question.CorrectIndex = request.CorrectIndex.Value;
        if (request.ExplanationSpecified)
            question.Explanation = string.IsNullOrEmpty(explanation)
                ? null
                : explanation;
        question.Revision = Guid.NewGuid();
        question.UpdatedAt = clock.GetUtcNow();
        if (!await persistence.TrySaveAsync(question, expectedRevision, ct))
            throw Conflict();
        return QuestionBankQuestionResponse.From(question);
    }

    public Task<QuestionBankQuestionResponse> CloneAsync(
        Actor actor,
        Guid id,
        ChangeQuestionStateRequest command,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                var question = await FindOwnedAsync(current, id, ct);
                if (question.Revision != command.Revision)
                    throw Conflict();
                var request = new SaveQuestionRequest(
                    question.Prompt,
                    question.Options,
                    question.CorrectIndex,
                    null,
                    Level: question.Level
                )
                {
                    Explanation = question.Explanation,
                };
                return await SaveCoreAsync(current, null, request, ct);
            },
            ct
        );

    public Task ArchiveAsync(
        Actor actor,
        Guid id,
        ChangeQuestionStateRequest command,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                var question = await FindOwnedAsync(current, id, ct);
                if (
                    question.Revision != command.Revision
                    || question.ArchivedAt.HasValue
                )
                    throw Conflict();
                var expectedRevision = question.Revision;
                question.ArchivedAt = question.UpdatedAt = clock.GetUtcNow();
                question.Revision = Guid.NewGuid();
                if (
                    !await persistence.TrySaveAsync(
                        question,
                        expectedRevision,
                        ct
                    )
                )
                    throw Conflict();
                return true;
            },
            ct
        );

    private async Task<QuestionBankEntry> FindOwnedAsync(
        Actor actor,
        Guid id,
        CancellationToken ct
    )
    {
        RequireAuthor(actor);
        return await persistence.FindOwnedAsync(actor.Id, id, ct)
            ?? throw Missing();
    }
}
