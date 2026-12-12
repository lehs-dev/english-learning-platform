using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Infrastructure.AcademicDemo.Contracts;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicQuestionBank(
    StudyDbContext db,
    ICourseRepository courses,
    CourseUseCases studio,
    IPrivilegedContentTransaction security,
    TimeProvider clock
)
{
    private static readonly JsonSerializerOptions Json = new(
        JsonSerializerDefaults.Web
    );
    private const int PageSize = 15;
    private static readonly string[] Levels = ["A1", "A2", "B1", "B2", "C1"];

    public async Task<object> ListAsync(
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
        var query = db.Set<AcademicQuestion>()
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
            return new
            {
                page,
                hasMore = false,
                items = Array.Empty<object>(),
            };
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
        return new
        {
            page,
            hasMore = rows.Length > PageSize,
            items = rows.Take(PageSize)
                .Select(row =>
                    Project(row, usage.GetValueOrDefault(row.Id.ToString("N")))
                ),
        };
    }

    public async Task<object> SelectAsync(
        Actor actor,
        QuestionSelection input,
        CancellationToken ct
    )
    {
        RequireAuthor(actor);
        var min = Array.IndexOf(Levels, RequiredLevel(input.MinLevel));
        var max = Array.IndexOf(Levels, RequiredLevel(input.MaxLevel));
        var excluded = input.ExcludeIds ?? [];
        if (
            min > max
            || input.Count is < 1 or > QuizExercise.MaxQuestions
            || excluded.Length > QuizExercise.MaxQuestions
            || excluded.Contains(Guid.Empty)
            || excluded.Distinct().Count() != excluded.Length
        )
            throw AcademicStudy.Invalid(
                $"Chọn từ 1 đến {QuizExercise.MaxQuestions} câu và khoảng trình độ hợp lệ."
            );

        var range = Levels[min..(max + 1)];
        var byLevel = range.ToDictionary(
            level => level,
            _ => new Queue<AcademicQuestion>(),
            StringComparer.Ordinal
        );
        var candidates = db.Set<AcademicQuestion>()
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
                && CanUseInQuiz(row, Options(row))
            )
                bucket.Enqueue(row);
            if (byLevel.Values.All(queue => queue.Count == input.Count))
                break;
        }

        var available = byLevel.Values.Sum(queue => queue.Count);
        if (available < input.Count)
            throw AcademicStudy.Invalid(
                $"Kho câu hỏi có {available} câu phù hợp. Giảm số câu hoặc mở rộng khoảng trình độ."
            );

        var items = new List<object>(input.Count);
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
        return new { items };
    }

    public Task<object> SaveAsync(
        Actor actor,
        Guid? id,
        QuestionInput input,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            current => SaveCoreAsync(current, id, input, ct),
            ct
        );

    private async Task<object> SaveCoreAsync(
        Actor actor,
        Guid? id,
        QuestionInput input,
        CancellationToken ct
    )
    {
        var row = id is Guid key ? await FindOwnedAsync(actor, key, ct) : null;
        RequireAuthor(actor);
        if (
            row is not null
            && (row.Revision != input.Revision || row.ArchivedAt.HasValue)
        )
            throw Conflict();
        if (
            !string.IsNullOrWhiteSpace(input.Passage)
            || input.AudioAssetId.HasValue
        )
            throw AcademicStudy.Invalid(
                "Đưa ngữ cảnh vào nội dung câu hỏi. Hãy gắn âm thanh vào bài học."
            );
        var options = input.Options?.Select(option => option?.Trim()).ToArray();
        if (
            !HasFourOptions(options)
            || input.CorrectIndex is not (>= 0 and <= 3)
        )
            throw AcademicStudy.Invalid(
                "Nhập đúng bốn lựa chọn khác nhau và chọn một đáp án đúng."
            );
        var level = RequiredLevel(input.Level ?? row?.Level);
        var explanation = input.Explanation?.Trim();
        if (explanation is { Length: > 2000 })
            throw AcademicStudy.Invalid(
                "Giải thích đáp án được nhập tối đa 2000 ký tự."
            );
        var fresh = row is null;
        row ??= new() { Id = Guid.NewGuid(), TeacherId = actor.Id };
        row.Prompt = Required(input.Prompt, 2000);
        row.Level = level;
        row.OptionsJson = JsonSerializer.Serialize(options, Json);
        row.CorrectIndex = input.CorrectIndex.Value;
        if (input.ExplanationSpecified)
            row.Explanation = string.IsNullOrEmpty(explanation)
                ? null
                : explanation;
        row.Revision = Guid.NewGuid();
        row.UpdatedAt = clock.GetUtcNow();
        if (fresh)
            db.Add(row);
        await CommitAsync(ct);
        return Project(row);
    }

    public Task<object> CloneAsync(
        Actor actor,
        Guid id,
        QuestionCommand command,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                var row = await FindOwnedAsync(current, id, ct);
                if (row.Revision != command.Revision)
                    throw Conflict();
                var input = new QuestionInput(
                    row.Prompt,
                    Options(row),
                    row.CorrectIndex,
                    null,
                    Level: row.Level
                )
                {
                    Explanation = row.Explanation,
                };
                return await SaveCoreAsync(current, null, input, ct);
            },
            ct
        );

    public Task ArchiveAsync(
        Actor actor,
        Guid id,
        QuestionCommand command,
        CancellationToken ct
    ) =>
        security.ExecuteAsync(
            actor,
            Permissions.Create,
            async current =>
            {
                var row = await FindOwnedAsync(current, id, ct);
                if (row.Revision != command.Revision || row.ArchivedAt.HasValue)
                    throw Conflict();
                row.ArchivedAt = row.UpdatedAt = clock.GetUtcNow();
                row.Revision = Guid.NewGuid();
                await CommitAsync(ct);
                return true;
            },
            ct
        );

    public async Task<CourseDto> SaveQuizAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid? blockId,
        QuizInput input,
        CancellationToken ct
    )
    {
        RequireAuthor(actor);
        var title = Required(input.Title, 160);
        if (
            input.QuestionIds
                is not { Length: >= 1 and <= QuizExercise.MaxQuestions } ids
            || ids.Distinct().Count() != ids.Length
            || ids.Contains(Guid.Empty)
        )
            throw AcademicStudy.Invalid("Chọn các câu hỏi khác nhau cho Quiz.");
        var saved = blockId is Guid existingBlock
            ? await ReadDraftQuizAsync(
                actor,
                versionId,
                lessonId,
                existingBlock,
                input.Revision,
                ct
            )
            : null;
        var retained = saved?.Prompt.Questions.ToDictionary(
            question => question.Id,
            StringComparer.Ordinal
        ) ?? [];
        var refresh = input.RefreshQuestionIds ?? [];
        if (
            refresh.Length > ids.Length
            || refresh.Distinct().Count() != refresh.Length
            || refresh.Any(id =>
                !ids.Contains(id) || !retained.ContainsKey(id.ToString("N"))
            )
        )
            throw AcademicStudy.Invalid(
                "Chỉ có thể cập nhật các câu hỏi đã có trong Quiz."
            );
        var requested = ids.Where(id =>
                !retained.ContainsKey(id.ToString("N")) || refresh.Contains(id)
            )
            .ToArray();
        var source = await db.Set<AcademicQuestion>()
            .AsNoTracking()
            .Where(row =>
                row.TeacherId == actor.Id
                && row.ArchivedAt == null
                && requested.Contains(row.Id)
            )
            .ToDictionaryAsync(row => row.Id, ct);
        if (source.Count != requested.Length)
            throw AcademicStudy.Missing();
        var questions = new List<QuizQuestion>();
        var keys = new List<QuizKey>();
        foreach (var id in ids)
        {
            var questionId = id.ToString("N");
            if (!source.TryGetValue(id, out var row))
            {
                var question = retained[questionId];
                questions.Add(question);
                keys.Add(saved!.AnswerFor(question));
                continue;
            }
            var texts = Options(row);
            if (!CanUseInQuiz(row, texts))
                throw AcademicStudy.Invalid(
                    "Chọn câu hỏi văn bản có trình độ A1–C1 và bốn lựa chọn khi thêm vào trắc nghiệm."
                );
            var options = texts
                .Select(
                    (text, index) =>
                        new QuizOption($"{questionId}-{index}", text)
                )
                .ToArray();
            questions.Add(new(questionId, row.Prompt, options));
            keys.Add(
                new(questionId, options[row.CorrectIndex].Id, row.Explanation)
            );
        }
        var prompt = JsonSerializer.Serialize(
            new QuizPrompt(title, questions.ToArray()),
            Json
        );
        var rubric = JsonSerializer.Serialize(
            new QuizRubric(keys.ToArray()),
            Json
        );
        return blockId is Guid block
            ? await studio.EditQuizAsync(
                actor,
                versionId,
                lessonId,
                block,
                input.Revision,
                prompt,
                rubric,
                ct
            )
            : await studio.AddQuizAsync(
                actor,
                versionId,
                lessonId,
                input.Revision,
                prompt,
                rubric,
                ids.Length,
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
            throw AcademicStudy.Missing();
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
            throw AcademicStudy.Missing();
        }
    }

    private async Task<AcademicQuestion> FindOwnedAsync(
        Actor actor,
        Guid id,
        CancellationToken ct
    )
    {
        RequireAuthor(actor);
        return await db.Set<AcademicQuestion>()
            .SingleOrDefaultAsync(
                row => row.Id == id && row.TeacherId == actor.Id,
                ct
            )
            ?? throw AcademicStudy.Missing();
    }

    private static void RequireAuthor(Actor actor)
    {
        if (actor.AccountKind != "Teacher" || !actor.Has(Permissions.Create))
            throw new UseCaseException(
                403,
                "academic.question_bank_forbidden",
                "Bạn không có quyền soạn câu hỏi."
            );
    }

    private static object Project(AcademicQuestion row, int? uses = null)
    {
        var options = Options(row);
        return new
        {
            row.Id,
            row.Prompt,
            row.Revision,
            row.Level,
            row.Skill,
            row.Topic,
            options,
            row.CorrectIndex,
            row.Explanation,
            row.Passage,
            row.AudioAssetId,
            row.ArchivedAt,
            row.UpdatedAt,
            uses,
            canUseInQuiz = CanUseInQuiz(row, options),
        };
    }

    private static string[] Options(AcademicQuestion row) =>
        JsonSerializer.Deserialize<string[]>(row.OptionsJson, Json)!;

    private static bool CanUseInQuiz(AcademicQuestion row, string[] options) =>
        Levels.Contains(row.Level, StringComparer.Ordinal)
        && HasFourOptions(options.Select(option => option?.Trim()).ToArray())
        && row.CorrectIndex is >= 0 and <= 3
        && row.Passage is null
        && row.AudioAssetId is null;

    private static bool HasFourOptions(string?[]? options) =>
        options is { Length: 4 }
        && options.All(option => option is { Length: >= 1 and <= 600 })
        && options.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 4;

    private static string RequiredLevel(string? value) =>
        value?.Trim().ToUpperInvariant() is { } level
        && Levels.Contains(level, StringComparer.Ordinal)
            ? level
            : throw AcademicStudy.Invalid("Chọn trình độ từ A1 đến C1.");

    private static string Required(string? value, int max)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
            throw AcademicStudy.Invalid("Điền đầy đủ thông tin câu hỏi.");
        if (text.Length > max)
            throw AcademicStudy.Invalid(
                "Nội dung câu hỏi vượt độ dài cho phép."
            );
        return text;
    }

    private async Task CommitAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict();
        }
    }

    private static UseCaseException Conflict() =>
        new(
            409,
            "academic.question_changed",
            "Câu hỏi đã thay đổi. Hãy tải lại."
        );
}
