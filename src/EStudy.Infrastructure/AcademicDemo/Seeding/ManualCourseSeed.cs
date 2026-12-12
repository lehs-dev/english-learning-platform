using System.Text.Json;
using EStudy.Application.Content;
using EStudy.Domain.Content;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.AcademicDemo;

internal static class ManualCourseSeed
{
    private static Guid QaV2(Guid id) =>
        AcademicBootstrap.Stable($"manual-qa-v2-{id}");

    private static Guid QuizV3(Guid id) =>
        AcademicBootstrap.Stable($"course-quiz-v3-{id}");

    internal static async Task SeedManualQaCoursesAsync(
        IServiceProvider root,
        IServiceProvider services,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var db = services.GetRequiredService<StudyDbContext>();
        var courses = services.GetRequiredService<ICourseRepository>();
        var publications =
            services.GetRequiredService<CoursePublicationStore>();
        QaCourse[] samples =
        [
            new(
                AcademicBootstrap.Stable("course-sentence"),
                AcademicBootstrap.SentenceCourse,
                AcademicBootstrap.Teacher,
                ["listening", "speaking", "writing"]
            ),
            new(
                AcademicBootstrap.Stable("course-grammar"),
                AcademicBootstrap.GrammarCourse,
                AcademicBootstrap.Teacher,
                ["grammar", "reading"]
            ),
            new(
                AcademicBootstrap.Stable("course-paid-travel"),
                AcademicBootstrap.Stable("version-paid-travel"),
                AcademicBootstrap.Teacher,
                ["travel", "writing"]
            ),
            Polish("first-steps", 0, ["writing", "vocabulary"]),
            Polish("school", 1, ["writing", "vocabulary"]),
            Polish("out-and-about", 2, ["writing", "vocabulary"]),
            Polish("travel", 0, ["travel", "writing"]),
            Polish("daily-routine", 3, ["writing", "grammar"]),
            Polish("work", 4, ["writing"]),
            Polish("interviews", 1, ["writing", "vocabulary"]),
            Polish("discussion", 2, ["writing", "grammar"]),
        ];

        foreach (var sample in samples)
        {
            await PublishFixtureAsync(sample, 2, QaV2, draft =>
            {
                if (draft.CourseId == samples[1].CourseId)
                {
                    var lesson = draft.Lessons.Single();
                    var block = lesson.Blocks.Single(b =>
                        b.Exercise is not null
                    );
                    draft.EditLesson(
                        lesson.Id,
                        lesson.Title,
                        "Đọc câu rồi nhập từ hoặc cụm từ còn thiếu.",
                        Guid.NewGuid(),
                        Guid.Empty
                    );
                    draft.RemoveExercise(lesson.Id, block.Id, Guid.NewGuid());
                    draft.AddExercise(
                        lesson.Id,
                        ExerciseType.FillBlank,
                        JsonSerializer.Serialize(
                            new { prompt = "She ___ a student." }
                        ),
                        JsonSerializer.Serialize(
                            new { acceptedAnswers = new[] { new[] { "is" } } }
                        ),
                        "Dùng is với chủ ngữ she.",
                        1,
                        true,
                        Guid.NewGuid(),
                        AcademicBootstrap.Stable(
                            "manual-qa-grammar-fill-block"
                        ),
                        AcademicBootstrap.Stable(
                            "manual-qa-grammar-fill-exercise"
                        )
                    );
                }
                else if (draft.CourseId == samples[0].CourseId)
                {
                    var lesson = draft.Lessons.Single();
                    var block = lesson.Blocks.Single(b =>
                        b.Exercise is not null
                    );
                    draft.EditLesson(
                        lesson.Id,
                        lesson.Title,
                        "Trong mục Video luyện tập, mở bài English greetings · EStudy. Nghe mẫu chào hỏi, nhại theo rồi tự giới thiệu. Sau đó trở lại để viết lời giới thiệu của Minh.",
                        Guid.NewGuid(),
                        Guid.Empty
                    );
                    draft.EditTypingExercise(
                        lesson.Id,
                        block.Id,
                        "Dịch sang tiếng Anh. Viết lại toàn bộ câu hoàn chỉnh.\nXin chào, tôi là Minh.",
                        "Hello, I am Minh.",
                        Guid.NewGuid()
                    );
                }
                return Task.CompletedTask;
            });
        }
        await SeedCurriculumAsync(2, QaV2);

        var sentenceV2 = samples[0] with
        {
            SourceId = QaV2(AcademicBootstrap.SentenceCourse),
        };
        var grammarV2 = samples[1] with
        {
            SourceId = QaV2(AcademicBootstrap.GrammarCourse),
        };
        DemoQuizQuestion[] sentenceQuestions =
        [
            new(
                "Minh gặp bạn mới. Câu nào có nghĩa “Xin chào, tôi là Minh”?",
                [
                    "Goodbye, Minh.",
                    "Hello, I am Minh.",
                    "How are you, Minh?",
                    "Hello, you are Minh.",
                ],
                1
            ),
            new(
                "Chọn lời chào phù hợp khi gặp một người vào buổi sáng.",
                ["Good night.", "See you later.", "Good morning.", "Goodbye."],
                2
            ),
            new(
                "Bạn vừa được giới thiệu với một người. Bạn có thể nói gì?",
                [
                    "Nice to meet you.",
                    "I am at home.",
                    "It is late.",
                    "Where is the station?",
                ],
                0
            ),
        ];
        DemoQuizQuestion[] grammarQuestions =
        [
            new("She ___ a student.", ["am", "are", "be", "is"], 3),
            new("I ___ ready for class.", ["am", "is", "are", "be"], 0),
            new("They ___ in the classroom.", ["is", "be", "are", "am"], 2),
        ];
        await PublishFixtureAsync(sentenceV2, 3, QuizV3, draft =>
            ReplaceWithQuiz(
                draft,
                "Làm quen và chào hỏi",
                "Trong mục Video luyện tập, mở bài English greetings · EStudy. Nghe mẫu, rồi chọn lời chào hoặc lời giới thiệu phù hợp.",
                sentenceQuestions
            )
        );
        await PublishFixtureAsync(grammarV2, 3, QuizV3, draft =>
            ReplaceWithQuiz(
                draft,
                "Động từ to be",
                "Dùng am với I, is với he, she, it và are với you, we, they. Chọn từ phù hợp để hoàn chỉnh từng câu.",
                grammarQuestions
            )
        );
        await SetOriginalQuestionLevelsAsync(sentenceV2, sentenceQuestions);
        await SetOriginalQuestionLevelsAsync(grammarV2, grammarQuestions);
        await SeedCurriculumAsync(3, id => QuizV3(QaV2(id)));

        var teaching = PublishedLessonSeed.ReadLessonSamples();
        await PublishFixtureAsync(
            samples[0] with
            {
                SourceId = QuizV3(sentenceV2.SourceId),
            },
            4,
            PublishedLessonSeed.LessonRevision,
            draft =>
                PublishedLessonSeed.ReplaceSampleLessonsAsync(
                    db,
                    draft,
                    teaching,
                    ["greetings"],
                    now,
                    ct
                )
        );
        await PublishFixtureAsync(
            samples[1] with
            {
                SourceId = QuizV3(grammarV2.SourceId),
            },
            4,
            PublishedLessonSeed.LessonRevision,
            draft =>
                PublishedLessonSeed.ReplaceSampleLessonsAsync(
                    db,
                    draft,
                    teaching,
                    ["to-be"],
                    now,
                    ct
                )
        );
        await PublishFixtureAsync(
            samples[2] with
            {
                SourceId = QaV2(samples[2].SourceId),
            },
            3,
            PublishedLessonSeed.LessonRevision,
            draft =>
                PublishedLessonSeed.ReplaceSampleLessonsAsync(
                    db,
                    draft,
                    teaching,
                    ["paid-travel"],
                    now,
                    ct
                )
        );
        foreach (
            var sample in SampleCourseSeed.Courses.Where(course =>
                course.Status == PublicationStatus.Published
            )
        )
        {
            var fixture = samples.Single(row =>
                row.CourseId
                == AcademicBootstrap.Stable("polish-course-" + sample.Key)
            );
            await PublishFixtureAsync(
                fixture with
                {
                    SourceId = QaV2(fixture.SourceId),
                },
                3,
                PublishedLessonSeed.LessonRevision,
                draft =>
                    PublishedLessonSeed.ReplaceSampleLessonsAsync(
                        db,
                        draft,
                        teaching,
                        sample.Sources,
                        now,
                        ct
                    )
            );
        }
        await SeedCurriculumAsync(4, id =>
            PublishedLessonSeed.LessonRevision(QuizV3(QaV2(id)))
        );

        foreach (
            var fixture in ReviewLessonSeed.ReviewLessonFixtures(
                services.GetRequiredService<AcademicCatalog>()
            )
        )
        {
            var sample = fixture.Course;
            if (
                await db
                    .CourseVersions.AsNoTracking()
                    .AnyAsync(
                        version =>
                            version.Id == sample.SourceId
                            && version.Status == PublicationStatus.Published,
                        ct
                    )
            )
            {
                await PublishFixtureAsync(
                    sample,
                    2,
                    PublishedLessonSeed.LessonRevision,
                    draft =>
                        ReviewLessonSeed.PrepareReviewLessonsAsync(
                            db,
                            draft,
                            teaching,
                            fixture,
                            now,
                            ct
                        ),
                    source =>
                        ReviewLessonSeed.IsOriginalReviewFixture(
                            source,
                            fixture
                        )
                );
            }
            else
                await ReviewLessonSeed.UpgradeReviewLessonsAsync(
                    db,
                    courses,
                    publications,
                    teaching,
                    fixture,
                    now,
                    ct
                );
        }

        async Task PublishFixtureAsync(
            QaCourse sample,
            int number,
            Func<Guid, Guid> physicalId,
            Func<CourseVersion, Task> prepare,
            Func<CourseVersion, bool>? eligible = null
        )
        {
            // The same publication lock protects concurrent enrollments and Teacher/Admin changes.
            await publications.InTransactionAsync(
                sample.CourseId,
                PublicationLock.Exclusive,
                async () =>
                {
                    var active = await publications.FindActiveAsync(
                        sample.CourseId,
                        ct
                    );
                    if (
                        active is null
                        || active.IsBlocked
                        || active.Window.CourseVersionId != sample.SourceId
                        || await db.CourseVersions.AnyAsync(
                            v =>
                                v.CourseId == sample.CourseId
                                && v.Number >= number,
                            ct
                        )
                    )
                        return false;

                    var source = await courses.FindAsync(sample.SourceId, ct);
                    if (
                        source is null
                        || source.CourseId != sample.CourseId
                        || source.AuthorId != sample.AuthorId
                        || source.Status != PublicationStatus.Published
                        || source.Number != number - 1
                        || eligible?.Invoke(source) == false
                    )
                        return false;

                    var ids = source
                        .SnapshotEntityIds()
                        .ToDictionary(id => id, physicalId);
                    var draft = source.CloneAsDraft(
                        number,
                        Guid.NewGuid(),
                        ids,
                        now
                    );
                    if (number == 2)
                    {
                        var tags = await db
                            .Topics.Where(topic =>
                                sample.Tags.Contains(topic.Slug)
                            )
                            .ToArrayAsync(ct);
                        draft.EditDetails(
                            source.Title,
                            source.Summary,
                            source.Objective,
                            Guid.NewGuid(),
                            topics: tags
                        );
                    }
                    await prepare(draft);
                    draft.SubmitForReview(
                        Guid.NewGuid(),
                        AcademicBootstrap.Stable(
                            $"manual-qa-review-{draft.Id}"
                        ),
                        now
                    );
                    draft.Approve(AcademicBootstrap.Admin, Guid.NewGuid(), now);
                    draft.Publish(AcademicBootstrap.Admin, now, Guid.NewGuid());

                    // SQL Server's filtered index permits only one open window per course.
                    active.Window.End(now);
                    await db.SaveChangesAsync(ct);
                    courses.Add(draft);
                    publications.Add(
                        PublicationWindow.Open(
                            AcademicBootstrap.Stable(
                                $"manual-qa-publication-{draft.Id}"
                            ),
                            draft,
                            AcademicBootstrap.Admin,
                            now
                        )
                    );
                    await db.SaveChangesAsync(ct);
                    return true;
                },
                ct
            );
        }

        async Task SeedCurriculumAsync(int number, Func<Guid, Guid> physicalId)
        {
            var sentence = await publications.FindActiveAsync(
                samples[0].CourseId,
                ct
            );
            var grammar = await publications.FindActiveAsync(
                samples[1].CourseId,
                ct
            );
            if (
                sentence?.Window.CourseVersionId
                    != physicalId(AcademicBootstrap.SentenceCourse)
                || grammar?.Window.CourseVersionId
                    != physicalId(AcademicBootstrap.GrammarCourse)
            )
                return;

            var curriculum = new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["DemoCurriculum:SentenceVersionId"] = physicalId(
                                AcademicBootstrap.SentenceCourse
                            )
                            .ToString(),
                        ["DemoCurriculum:SentenceLessonId"] = physicalId(
                                AcademicBootstrap.Stable("lesson-sentence")
                            )
                            .ToString(),
                        ["DemoCurriculum:GrammarVersionId"] = physicalId(
                                AcademicBootstrap.GrammarCourse
                            )
                            .ToString(),
                        ["DemoCurriculum:GrammarLessonId"] = physicalId(
                                AcademicBootstrap.Stable("lesson-grammar")
                            )
                            .ToString(),
                    }
                )
                .Build();
            await LocalDemoCurriculum.SeedAcademicRevisionAsync(
                root,
                curriculum,
                number,
                ct
            );
        }

        async Task SetOriginalQuestionLevelsAsync(
            QaCourse sample,
            DemoQuizQuestion[] items
        )
        {
            foreach (
                var (item, index) in items.Select(
                    (item, index) => (item, index)
                )
            )
            {
                var id = AcademicBootstrap.Stable(
                    $"course-quiz-bank-{sample.CourseId}-{index}"
                );
                var options = JsonSerializer.Serialize(
                    item.Options,
                    AcademicCatalog.Json
                );
                await db.Set<AcademicQuestion>()
                    .Where(row =>
                        row.Id == id
                        && row.TeacherId == sample.AuthorId
                        && row.Level == ""
                        && row.Prompt == item.Prompt
                        && row.OptionsJson == options
                        && row.CorrectIndex == item.CorrectIndex
                    )
                    .ExecuteUpdateAsync(
                        update =>
                            update
                                .SetProperty(row => row.Level, "A1")
                                .SetProperty(
                                    row => row.Revision,
                                    row => Guid.NewGuid()
                                ),
                        ct
                    );
            }
        }

        Task ReplaceWithQuiz(
            CourseVersion draft,
            string title,
            string instruction,
            DemoQuizQuestion[] items
        )
        {
            var lesson = draft.Lessons.Single();
            var existing = lesson.Blocks.Single(block =>
                block.Exercise is not null
            );
            draft.EditLesson(
                lesson.Id,
                lesson.Title,
                instruction,
                Guid.NewGuid(),
                Guid.Empty
            );
            draft.RemoveExercise(lesson.Id, existing.Id, Guid.NewGuid());

            var questions = new List<QuizQuestion>();
            var answers = new List<QuizKey>();
            for (var index = 0; index < items.Length; index++)
            {
                var item = items[index];
                var id = AcademicBootstrap.Stable(
                    $"course-quiz-bank-{draft.CourseId}-{index}"
                );
                db.Add(
                    new AcademicQuestion
                    {
                        Id = id,
                        TeacherId = draft.AuthorId,
                        Level = draft.Level.ToString(),
                        Prompt = item.Prompt,
                        OptionsJson = JsonSerializer.Serialize(
                            item.Options,
                            AcademicCatalog.Json
                        ),
                        CorrectIndex = item.CorrectIndex,
                        UpdatedAt = now,
                        Revision = Guid.NewGuid(),
                    }
                );
                var key = id.ToString("N");
                var options = item
                    .Options.Select(
                        (text, i) => new QuizOption($"{key}-{i}", text)
                    )
                    .ToArray();
                questions.Add(new(key, item.Prompt, options));
                answers.Add(new(key, options[item.CorrectIndex].Id, null));
            }
            draft.AddExercise(
                lesson.Id,
                ExerciseType.Quiz,
                JsonSerializer.Serialize(
                    new QuizPrompt(title, questions.ToArray()),
                    AcademicCatalog.Json
                ),
                JsonSerializer.Serialize(
                    new QuizRubric(answers.ToArray()),
                    AcademicCatalog.Json
                ),
                null,
                items.Length,
                false,
                Guid.NewGuid(),
                AcademicBootstrap.Stable($"course-quiz-block-{draft.Id}"),
                AcademicBootstrap.Stable($"course-quiz-exercise-{draft.Id}")
            );
            return Task.CompletedTask;
        }
    }

    internal static QaCourse Polish(
        string key,
        int teacherIndex,
        string[] tags
    ) =>
        new(
            AcademicBootstrap.Stable("polish-course-" + key),
            AcademicBootstrap.Stable($"polish-course-{key}-v1"),
            teacherIndex == 0
                ? AcademicBootstrap.Teacher
                : AcademicBootstrap.Stable(
                    $"polish-teacher-{teacherIndex + 1}"
                ),
            tags
        );
}
