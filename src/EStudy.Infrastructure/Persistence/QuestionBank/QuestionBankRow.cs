namespace EStudy.Infrastructure.Persistence.QuestionBank;

internal sealed class QuestionBankRow
{
    public Guid Id { get; init; }
    public Guid TeacherId { get; init; }
    public string Prompt { get; set; } = "";
    public string Level { get; set; } = "";
    public string Skill { get; set; } = "";
    public string Topic { get; set; } = "";
    public string OptionsJson { get; set; } = "";
    public int CorrectIndex { get; set; }
    public string? Explanation { get; set; }
    public string? Passage { get; set; }
    public Guid? AudioAssetId { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
    public Guid Revision { get; set; }
}
