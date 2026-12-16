using EStudy.Application.Content.QuestionBank;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.QuestionBank;
using Microsoft.EntityFrameworkCore;
using static EStudy.Application.Content.QuestionBank.QuestionBankPolicy;

namespace EStudy.Infrastructure.Content.QuestionBank;

public sealed class QuestionBankQueries(StudyDbContext db)
    : IQuestionBankQueries
{
    private const int PageSize = 15;

    public async Task<QuestionBankPageResponse> ListAsync(
        Actor actor,
        string? q,
        string? level,
        string? skill,
        string? topic,
        bool archived,
        int page,
        CancellationToken ct
    )
    {
        RequireAuthor(actor);
        page = Math.Clamp(page, 1, 1000);
        var query = db.Set<QuestionBankRow>()
            .AsNoTracking()
            .Where(row =>
                row.TeacherId == actor.Id
                && (row.ArchivedAt != null) == archived
            );
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(row => row.Prompt.Contains(q.Trim()));
        if (!string.IsNullOrWhiteSpace(level))
        {
            var proficiency = RequiredLevel(level);
            query = query.Where(row => row.Level == proficiency);
        }
        if (!string.IsNullOrWhiteSpace(skill))
            query = query.Where(row => row.Skill == skill);
        if (!string.IsNullOrWhiteSpace(topic))
            query = query.Where(row => row.Topic.Contains(topic.Trim()));
        var rows = await query
            .OrderByDescending(row => row.UpdatedAt)
            .ThenBy(row => row.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize + 1)
            .ToArrayAsync(ct);
        if (rows.Length == 0)
            return new(page, false, []);
        var usage = (
            await db
                .Database.SqlQuery<QuestionUsage>(
                    $"""
                    SELECT item.[QuestionId], COUNT(*) AS [Uses]
                    FROM [content].[ContentBlocks] AS block
                    INNER JOIN [content].[Lessons] AS lesson ON lesson.[Id] = block.[LessonId]
                    INNER JOIN [content].[CourseVersions] AS course ON course.[Id] = lesson.[CourseVersionId]
                    CROSS APPLY OPENJSON(block.[Payload], '$.questions') WITH ([QuestionId] nvarchar(64) '$.id') AS item
                    WHERE course.[AuthorId] = {actor.Id} AND block.[SchemaVersion] = {QuizExercise.Version}
                        AND item.[QuestionId] IS NOT NULL
                    GROUP BY item.[QuestionId]
                    """
                )
                .ToListAsync(ct)
        ).ToDictionary(
            row => row.QuestionId,
            row => row.Uses,
            StringComparer.Ordinal
        );
        return new(
            page,
            rows.Length > PageSize,
            rows.Take(PageSize)
                .Select(row =>
                    Project(row, usage.GetValueOrDefault(row.Id.ToString("N")))
                )
                .ToArray()
        );
    }

    public async Task<SelectedQuizQuestionsResponse> SelectAsync(
        Actor actor,
        SelectQuizQuestionsRequest input,
        CancellationToken ct
    )
    {
        RequireAuthor(actor);
        var levels = QuestionBankPolicy.Levels.ToArray();
        var min = Array.IndexOf(levels, RequiredLevel(input.MinLevel));
        var max = Array.IndexOf(levels, RequiredLevel(input.MaxLevel));
        var excluded = input.ExcludeIds ?? [];
        if (
            min > max
            || input.Count is < 1 or > QuizExercise.MaxQuestions
            || excluded.Length > QuizExercise.MaxQuestions
            || excluded.Contains(Guid.Empty)
            || excluded.Distinct().Count() != excluded.Length
        )
            throw Invalid(
                $"Chọn từ 1 đến {QuizExercise.MaxQuestions} câu và khoảng trình độ hợp lệ."
            );

        var range = levels[min..(max + 1)];
        var byLevel = range.ToDictionary(
            level => level,
            _ => new Queue<QuestionBankRow>(),
            StringComparer.Ordinal
        );
        var candidates = db.Set<QuestionBankRow>()
            .AsNoTracking()
            .Where(row =>
                row.TeacherId == actor.Id
                && row.ArchivedAt == null
                && row.Passage == null
                && row.AudioAssetId == null
                && range.Contains(row.Level)
                && !excluded.Contains(row.Id)
            )
            .OrderByDescending(row => row.UpdatedAt)
            .ThenBy(row => row.Id);
        await foreach (
            var row in candidates.AsAsyncEnumerable().WithCancellation(ct)
        )
        {
            if (
                byLevel.TryGetValue(row.Level, out var bucket)
                && bucket.Count < input.Count
                && CanUseInQuiz(QuestionBankRowMapper.ToEntry(row))
            )
                bucket.Enqueue(row);
            if (byLevel.Values.All(queue => queue.Count == input.Count))
                break;
        }

        var available = byLevel.Values.Sum(queue => queue.Count);
        if (available < input.Count)
            throw Invalid(
                $"Kho câu hỏi có {available} câu phù hợp. Giảm số câu hoặc mở rộng khoảng trình độ."
            );

        var items = new List<QuestionBankQuestionResponse>(input.Count);
        // Draw one question per level each round, spreading a partial round across the available range.
        while (items.Count < input.Count)
        {
            var levelsWithQuestions = range
                .Where(level => byLevel[level].Count > 0)
                .ToArray();
            var lastLevel = levelsWithQuestions.Length - 1;
            var take = Math.Min(
                input.Count - items.Count,
                levelsWithQuestions.Length
            );
            for (var offset = 0; offset < take; offset++)
            {
                var index =
                    take == 1 ? lastLevel / 2 : offset * lastLevel / (take - 1);
                items.Add(
                    Project(byLevel[levelsWithQuestions[index]].Dequeue())
                );
            }
        }
        return new(items);
    }

    private static QuestionBankQuestionResponse Project(
        QuestionBankRow row,
        int? uses = null
    ) =>
        QuestionBankQuestionResponse.From(
            QuestionBankRowMapper.ToEntry(row),
            uses
        );
}
