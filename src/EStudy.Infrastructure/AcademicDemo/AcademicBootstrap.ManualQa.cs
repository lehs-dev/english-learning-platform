using System.Text.Json;
using EStudy.Application.Content;
using EStudy.Domain.Content;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace EStudy.Infrastructure.AcademicDemo;

public static partial class AcademicBootstrap
{
    private static Guid QaV2(Guid id) => Stable($"manual-qa-v2-{id}");

    private sealed record QaCourse(Guid CourseId, Guid SourceId, Guid AuthorId, string[] Tags);
    private static async Task SeedManualQaCoursesAsync(IServiceProvider root, IServiceProvider services, DateTimeOffset now, CancellationToken ct)
    {
        var db = services.GetRequiredService<StudyDbContext>();
        var courses = services.GetRequiredService<ICourseRepository>();
        var publications = services.GetRequiredService<ICoursePublications>();
        QaCourse[] samples =
        [
            new(Stable("course-sentence"), SentenceCourse, Teacher, ["listening", "speaking", "writing"]),
            new(Stable("course-grammar"), GrammarCourse, Teacher, ["grammar", "reading"]),
            new(Stable("course-paid-travel"), Stable("version-paid-travel"), Teacher, ["travel", "writing"]),
            Polish("first-steps", 0, ["writing", "vocabulary"]),
            Polish("school", 1, ["writing", "vocabulary"]),
            Polish("out-and-about", 2, ["writing", "vocabulary"]),
            Polish("travel", 0, ["travel", "writing"]),
            Polish("daily-routine", 3, ["writing", "grammar"]),
            Polish("work", 4, ["writing"]),
            Polish("interviews", 1, ["writing", "vocabulary"]),
            Polish("discussion", 2, ["writing", "grammar"])
        ];

        foreach (var sample in samples)
        {
            // The same publication lock protects concurrent enrollments and Teacher/Admin changes.
            await publications.InTransactionAsync(sample.CourseId, PublicationLock.Exclusive, async () =>
            {
                var active = await publications.FindActiveAsync(sample.CourseId, ct);
                if (active is null || active.IsBlocked || active.Window.CourseVersionId != sample.SourceId
                    || await db.CourseVersions.AnyAsync(v => v.CourseId == sample.CourseId && v.Number != 1, ct))
                    return false;

                var source = await courses.FindAsync(sample.SourceId, ct);
                if (source is null || source.CourseId != sample.CourseId || source.AuthorId != sample.AuthorId
                    || source.Status != PublicationStatus.Published || source.Number != 1)
                    return false;

                var ids = new Dictionary<Guid, Guid> { [source.Id] = QaV2(source.Id) };
                foreach (var section in source.Sections)
                {
                    ids.Add(section.Id, QaV2(section.Id));
                    foreach (var lesson in section.Lessons)
                    {
                        ids.Add(lesson.Id, QaV2(lesson.Id));
                        foreach (var block in lesson.Blocks)
                        {
                            ids.Add(block.Id, QaV2(block.Id));
                            if (block.Exercise is { } exercise)
                                ids.Add(exercise.Id, QaV2(exercise.Id));
                        }
                    }
                }

                var draft = source.CloneAsDraft(2, Guid.NewGuid(), ids, now);
                var tags = await db.Topics.Where(topic => sample.Tags.Contains(topic.Slug)).ToArrayAsync(ct);
                draft.EditDetails(source.Title, source.Summary, source.Objective, Guid.NewGuid(), topics: tags);
                if (source.Id == GrammarCourse)
                {
                    var lesson = draft.Lessons.Single();
                    var block = lesson.Blocks.Single(b => b.Exercise is not null);
                    draft.EditLesson(lesson.Id, lesson.Title, "Đọc câu rồi nhập từ hoặc cụm từ còn thiếu.", Guid.NewGuid(), Guid.Empty);
                    draft.RemoveExercise(lesson.Id, block.Id, Guid.NewGuid());
                    draft.AddExercise(lesson.Id, ExerciseType.FillBlank,
                        JsonSerializer.Serialize(new { prompt = "She ___ a student." }),
                        JsonSerializer.Serialize(new { acceptedAnswers = new[] { new[] { "is" } } }),
                        "Dùng is với chủ ngữ she.", 1, true, Guid.NewGuid(),
                        Stable("manual-qa-grammar-fill-block"), Stable("manual-qa-grammar-fill-exercise"));
                }
                else if (source.Id == SentenceCourse)
                {
                    var lesson = draft.Lessons.Single();
                    var block = lesson.Blocks.Single(b => b.Exercise is not null);
                    draft.EditLesson(lesson.Id, lesson.Title,
                        "Trong mục Video luyện tập, mở bài English greetings · EStudy. Nghe mẫu chào hỏi, nhại theo rồi tự giới thiệu. Sau đó trở lại để viết lời giới thiệu của Minh.",
                        Guid.NewGuid(), Guid.Empty);
                    draft.EditTypingExercise(lesson.Id, block.Id,
                        "Dịch sang tiếng Anh. Viết lại toàn bộ câu hoàn chỉnh.\nXin chào, tôi là Minh.",
                        "Hello, I am Minh.", Guid.NewGuid());
                }

                draft.SubmitForReview(Guid.NewGuid(), Stable($"manual-qa-review-{draft.Id}"), now);
                draft.Approve(Admin, Guid.NewGuid(), now);
                draft.Publish(Admin, now, Guid.NewGuid());

                // SQL Server's filtered index permits only one open window per course.
                active.Window.End(now);
                await db.SaveChangesAsync(ct);
                courses.Add(draft);
                publications.Add(PublicationWindow.Open(Stable($"manual-qa-publication-{draft.Id}"), draft, Admin, now));
                await db.SaveChangesAsync(ct);
                return true;
            }, ct);
        }

        var sentence = await publications.FindActiveAsync(samples[0].CourseId, ct);
        var grammar = await publications.FindActiveAsync(samples[1].CourseId, ct);
        if (sentence?.Window.CourseVersionId == QaV2(SentenceCourse) && grammar?.Window.CourseVersionId == QaV2(GrammarCourse))
        {
            var curriculum = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DemoCurriculum:SentenceVersionId"] = QaV2(SentenceCourse).ToString(),
                ["DemoCurriculum:SentenceLessonId"] = QaV2(Stable("lesson-sentence")).ToString(),
                ["DemoCurriculum:GrammarVersionId"] = QaV2(GrammarCourse).ToString(),
                ["DemoCurriculum:GrammarLessonId"] = QaV2(Stable("lesson-grammar")).ToString()
            }).Build();
            await LocalDemoCurriculum.SeedManualQaAsync(root, curriculum, ct);
        }

        static QaCourse Polish(string key, int teacherIndex, string[] tags) =>
            new(Stable("polish-course-" + key), Stable($"polish-course-{key}-v1"),
                teacherIndex == 0 ? Teacher : Stable($"polish-teacher-{teacherIndex + 1}"), tags);
    }
}
