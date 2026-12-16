namespace EStudy.Application.Content.QuestionBank;

public sealed record QuestionBankQuestionResponse(
    Guid Id,
    string Prompt,
    Guid Revision,
    string Level,
    string Skill,
    string Topic,
    string[] Options,
    int CorrectIndex,
    string? Explanation,
    string? Passage,
    Guid? AudioAssetId,
    DateTimeOffset? ArchivedAt,
    DateTimeOffset UpdatedAt,
    int? Uses,
    bool CanUseInQuiz
)
{
    public static QuestionBankQuestionResponse From(
        QuestionBankEntry entry,
        int? uses = null
    ) =>
        new(
            entry.Id,
            entry.Prompt,
            entry.Revision,
            entry.Level,
            entry.Skill,
            entry.Topic,
            entry.Options,
            entry.CorrectIndex,
            entry.Explanation,
            entry.Passage,
            entry.AudioAssetId,
            entry.ArchivedAt,
            entry.UpdatedAt,
            uses,
            QuestionBankPolicy.CanUseInQuiz(entry)
        );
}
