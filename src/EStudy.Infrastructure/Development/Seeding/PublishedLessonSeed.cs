using System.Text.Json;
using EStudy.Application.Media;
using EStudy.Domain.Content;
using EStudy.Domain.Media;
using EStudy.Infrastructure.Development;
using EStudy.Infrastructure.Media;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.QuestionBank;
using EStudy.Infrastructure.SelfStudy.Catalog;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Development.Seeding;

internal static class PublishedLessonSeed
{
    internal static Guid LessonRevision(Guid id) =>
        DemoBootstrap.Stable($"published-lesson-model-{id}");

    private static Stream OpenSampleResource(string name) =>
        typeof(DemoBootstrap).Assembly.GetManifestResourceStream(
            $"EStudy.Infrastructure.Development.Assets.{name}"
        )
        ?? throw new InvalidOperationException(
            $"Missing bundled lesson resource {name}."
        );

    internal static IReadOnlyDictionary<
        string,
        LessonSample
    > ReadLessonSamples()
    {
        using var stream = OpenSampleResource("published-lessons.json");
        return JsonSerializer.Deserialize<Dictionary<string, LessonSample>>(
            stream,
            EmbeddedStudyCatalog.Json
        )!;
    }

    internal static async Task ReplaceSampleLessonsAsync(
        StudyDbContext db,
        CourseVersion draft,
        IReadOnlyDictionary<string, LessonSample> teaching,
        string[] keys,
        DateTimeOffset now,
        CancellationToken ct,
        string[]? titles = null
    )
    {
        var lessons = draft
            .Sections.OrderBy(section => section.Position)
            .SelectMany(section =>
                section.Lessons.OrderBy(lesson => lesson.Position)
            )
            .ToArray();
        if (
            keys.Length != lessons.Length
            || titles is not null && titles.Length != lessons.Length
        )
            throw new InvalidOperationException(
                $"Lesson fixture count changed for {draft.Title}."
            );

        if (
            draft.Summary?.StartsWith(
                "Câu tiếng Anh và tình huống luyện tập",
                StringComparison.Ordinal
            ) == true
        )
            draft.EditDetails(
                draft.Title,
                $"Các bài giảng và tình huống tiếng Anh ở trình độ {draft.Level}.",
                "Hiểu cách dùng mẫu câu trong từng chủ đề và củng cố bằng trắc nghiệm.",
                Guid.NewGuid()
            );

        foreach (
            var (lesson, index) in lessons.Select(
                (lesson, index) => (lesson, index)
            )
        )
        {
            var key = keys[index];
            var sample = teaching[key];
            var previous = lesson.Blocks.SingleOrDefault(block =>
                block.SchemaVersion == QuizExercise.Version
            );
            var retained = previous is null
                ? null
                : draft.ReadQuiz(lesson.Id, previous.Id);
            var lessonText =
                sample.Note
                + "\n\nMẫu câu\n"
                + string.Join(
                    "\n",
                    sample.Examples.Select(pair => $"{pair[0]} — {pair[1]}")
                );
            draft.EditLesson(
                lesson.Id,
                titles?[index] ?? lesson.Title,
                lessonText,
                Guid.NewGuid(),
                DemoBootstrap.Stable($"lesson-guide-{lesson.Id}")
            );
            foreach (
                var block in lesson
                    .Blocks.Where(block => block.Exercise is not null)
                    .ToArray()
            )
                draft.RemoveExercise(lesson.Id, block.Id, Guid.NewGuid());

            if (BundledMediaCatalog.Lessons.TryGetValue(key, out var media))
            {
                var asset = await SeedLessonMediaAsync(
                    db,
                    draft.AuthorId,
                    media,
                    media.Primary,
                    now,
                    ct
                );
                var transcript = await SeedLessonMediaAsync(
                    db,
                    draft.AuthorId,
                    media,
                    media.Transcript,
                    now,
                    ct
                );
                var blockId = DemoBootstrap.Stable(
                    $"published-lesson-media-{lesson.Id}"
                );
                draft.AddInstructionBlock(
                    lesson.Id,
                    media.Title + " · Giọng đọc tổng hợp Anh–Anh.",
                    Guid.NewGuid(),
                    blockId
                );
                draft.AttachVideo(
                    blockId,
                    asset,
                    null,
                    transcript,
                    Guid.NewGuid(),
                    audio: media.Primary.Mime.StartsWith(
                        "audio/",
                        StringComparison.Ordinal
                    )
                );
            }

            var questions = retained?.Prompt.Questions.ToList() ?? [];
            var answers = questions
                .Select(question => retained!.AnswerFor(question))
                .ToList();
            var logicalLesson = lesson.LogicalId ?? lesson.Id;
            var prompts = questions
                .Select(row => row.Prompt.Trim())
                .Concat(sample.Questions.Select(row => row.Prompt.Trim()))
                .ToArray();
            if (
                prompts.Length is < 1 or > QuizExercise.MaxQuestions
                || prompts.Distinct(StringComparer.OrdinalIgnoreCase).Count()
                    != prompts.Length
            )
                throw new InvalidOperationException(
                    $"Invalid Quiz fixture for {key}."
                );

            foreach (
                var (item, questionIndex) in sample.Questions.Select(
                    (item, questionIndex) => (item, questionIndex)
                )
            )
            {
                if (
                    item.Options.Length != 4
                    || item.CorrectIndex is < 0 or > 3
                    || item.Options.Distinct(StringComparer.OrdinalIgnoreCase)
                        .Count() != 4
                )
                    throw new InvalidOperationException(
                        $"Invalid options for Quiz fixture {key}."
                    );
                var id = DemoBootstrap.Stable(
                    $"published-lesson-question-{logicalLesson}-{questionIndex}"
                );
                db.Add(
                    new QuestionBankRow
                    {
                        Id = id,
                        TeacherId = draft.AuthorId,
                        Level = draft.Level.ToString(),
                        Prompt = item.Prompt,
                        OptionsJson = JsonSerializer.Serialize(
                            item.Options,
                            EmbeddedStudyCatalog.Json
                        ),
                        CorrectIndex = item.CorrectIndex,
                        Explanation = item.Explanation,
                        UpdatedAt = now,
                        Revision = Guid.NewGuid(),
                    }
                );
                var questionId = id.ToString("N");
                var options = item
                    .Options.Select(
                        (text, optionIndex) =>
                            new QuizOption($"{questionId}-{optionIndex}", text)
                    )
                    .ToArray();
                questions.Add(new(questionId, item.Prompt, options));
                answers.Add(
                    new(
                        questionId,
                        options[item.CorrectIndex].Id,
                        item.Explanation
                    )
                );
            }

            draft.AddExercise(
                lesson.Id,
                ExerciseType.Quiz,
                JsonSerializer.Serialize(
                    new QuizPrompt(lesson.Title, questions.ToArray()),
                    EmbeddedStudyCatalog.Json
                ),
                JsonSerializer.Serialize(
                    new QuizRubric(answers.ToArray()),
                    EmbeddedStudyCatalog.Json
                ),
                null,
                questions.Count,
                false,
                Guid.NewGuid(),
                DemoBootstrap.Stable(
                    $"published-lesson-quiz-block-{lesson.Id}"
                ),
                DemoBootstrap.Stable(
                    $"published-lesson-quiz-exercise-{lesson.Id}"
                )
            );
        }
    }

    private static async Task<Guid> SeedLessonMediaAsync(
        StudyDbContext db,
        Guid ownerId,
        BundledLessonMedia media,
        BundledMediaFile file,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var id = DemoBootstrap.Stable(
            $"published-lesson-media-asset-{ownerId}-{file.Sha256}"
        );
        var assets = db.Set<MediaAsset>();
        // A second lesson can reference the same file before the first insert is saved.
        var existing = await assets.FindAsync([id], ct);
        if (existing is not null)
        {
            // Never republish a quarantined or changed fixture.
            existing.RequireReady();
            return id;
        }

        using var source = BundledMediaCatalog.OpenFile(file.File);
        using var staging = new MemoryStream();
        await source.CopyToAsync(staging, ct);
        staging.Position = 0;
        var verified = await MediaValidation.VerifyAsync(
            staging,
            file.Mime,
            StudyMediaPolicy.MaxBytes(file.Mime),
            StudyMediaPolicy.Mimes,
            new LocalMediaInspector(file.Mime, decode: false),
            ct
        );
        if (
            !verified.ContentHash.Equals(
                file.Sha256,
                StringComparison.OrdinalIgnoreCase
            )
        )
            throw new InvalidOperationException(
                $"Bundled lesson media checksum changed for {file.File}."
            );

        var rights = BundledMediaCatalog.RightsFor(media);
        var asset = MediaAsset.RegisterPendingScan(
            id,
            ownerId,
            $"seed-lessons/{id:N}",
            verified.ContentHash,
            verified.MimeType,
            verified.ByteLength,
            rights.License,
            rights.Evidence,
            rights.Attribution,
            now,
            Guid.NewGuid()
        );
        var payload = await PrivateMediaPayload.CaptureAsync(
            asset,
            verified,
            staging,
            ct
        );
        // This allowlisted asset was decoded offline before embedding.
        asset.RecordCleanScan(verified.ContentHash, Guid.NewGuid());
        assets.Add(asset);
        db.Add(payload);
        return id;
    }
}
