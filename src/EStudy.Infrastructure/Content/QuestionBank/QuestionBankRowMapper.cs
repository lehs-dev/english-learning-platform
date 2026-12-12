using System.Text.Json;
using EStudy.Application.Content.QuestionBank;
using EStudy.Infrastructure.Persistence.QuestionBank;

namespace EStudy.Infrastructure.Content.QuestionBank;

internal static class QuestionBankRowMapper
{
    private static readonly JsonSerializerOptions Json = new(
        JsonSerializerDefaults.Web
    );

    internal static QuestionBankEntry ToEntry(QuestionBankRow row) =>
        new()
        {
            Id = row.Id,
            TeacherId = row.TeacherId,
            Prompt = row.Prompt,
            Level = row.Level,
            Skill = row.Skill,
            Topic = row.Topic,
            Options = JsonSerializer.Deserialize<string[]>(
                row.OptionsJson,
                Json
            )!,
            CorrectIndex = row.CorrectIndex,
            Explanation = row.Explanation,
            Passage = row.Passage,
            AudioAssetId = row.AudioAssetId,
            UpdatedAt = row.UpdatedAt,
            ArchivedAt = row.ArchivedAt,
            Revision = row.Revision,
        };

    internal static void Apply(QuestionBankEntry entry, QuestionBankRow row)
    {
        row.Prompt = entry.Prompt;
        row.Level = entry.Level;
        row.Skill = entry.Skill;
        row.Topic = entry.Topic;
        row.OptionsJson = JsonSerializer.Serialize(entry.Options, Json);
        row.CorrectIndex = entry.CorrectIndex;
        row.Explanation = entry.Explanation;
        row.Passage = entry.Passage;
        row.AudioAssetId = entry.AudioAssetId;
        row.UpdatedAt = entry.UpdatedAt;
        row.ArchivedAt = entry.ArchivedAt;
        row.Revision = entry.Revision;
    }
}
