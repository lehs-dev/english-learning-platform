using System.Data;
using EStudy.Domain.Content;
using EStudy.Domain.Curricula;
using EStudy.Infrastructure.Development;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Development.Seeding;

public static class LocalDemoCurriculum
{
    private static readonly Guid PathId = Guid.Parse(
        "7fc67592-bd60-4db0-b286-ae4bf7d43000"
    );
    private static readonly Guid VersionId = Guid.Parse(
        "5628e789-32c8-4878-b06f-c56fbae4cfee"
    );

    public static Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        CancellationToken ct = default
    ) => SeedAsync(services, configuration, 1, ct);

    internal static Task SeedAcademicRevisionAsync(
        IServiceProvider services,
        IConfiguration configuration,
        int number,
        CancellationToken ct
    ) => SeedAsync(services, configuration, number, ct);

    private static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        int number,
        CancellationToken ct
    )
    {
        if (!services.GetRequiredService<IHostEnvironment>().IsDevelopment())
            throw new InvalidOperationException(
                "Demo curriculum requires Development."
            );

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StudyDbContext>();
        LocalDemoDatabase.Require(db);
        var sentence = CurriculumResource.SentenceLesson(
            Id(configuration, "SentenceVersionId"),
            Id(configuration, "SentenceLessonId")
        );
        var grammar = CurriculumResource.GrammarLesson(
            Id(configuration, "GrammarVersionId"),
            Id(configuration, "GrammarLessonId")
        );
        if (sentence.CourseVersionId == grammar.CourseVersionId)
            throw new InvalidOperationException(
                "Choose separate published courses for sentence practice and grammar."
            );

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            ct
        );
        await db.Database.ExecuteSqlRawAsync(
            """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'EStudy:DemoCurriculum', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51068, 'Could not lock the demo curriculum.', 1;
            """,
            ct
        );

        var versions = db.Set<CurriculumVersion>();
        var versionId =
            number == 1
                ? VersionId
                : EStudy.Infrastructure.Development.DemoBootstrap.Stable(
                    $"manual-qa-curriculum-v{number}"
                );
        var prior = await versions
            .AsNoTracking()
            .Include(version => version.Chapters)
                .ThenInclude(chapter => chapter.Items)
            .SingleOrDefaultAsync(
                version => version.PathId == PathId && version.Number == number,
                ct
            );
        if (prior is not null)
        {
            var resources = prior
                .Chapters.SelectMany(chapter => chapter.Items)
                .Select(item => item.Resource)
                .ToArray();
            if (
                prior.Id != versionId
                || prior.PublishedAt is null
                || !resources.Contains(sentence)
                || !resources.Contains(grammar)
            )
                throw new InvalidOperationException(
                    "The published demo path already pins different resources."
                );
            await transaction.CommitAsync(ct);
            return;
        }

        await RequirePublishedLessonAsync(db, sentence, ct);
        await RequirePublishedLessonAsync(db, grammar, ct);
        var vocabulary = await (
            from collection in db.Set<VocabularyCollectionRow>()
            join row in db.Set<VocabularyGroupRow>()
                on collection.Id equals row.CollectionId
            where
                collection.Slug == "di-lai-hang-ngay"
                && collection.IsPublished
                && row.Position == 1
                && row.Level == ProficiencyLevel.A1
                && db.Set<VocabularyGroupEntryRow>()
                    .Any(link =>
                        link.GroupId == row.Id
                        && AuthoredVocabulary
                            .Active(db)
                            .Any(entry =>
                                entry.Id == link.EntryId
                                && entry.LanguageCode == "en"
                            )
                    )
            select new { CollectionId = collection.Id, GroupId = row.Id }
        ).SingleOrDefaultAsync(ct)
            ?? throw new InvalidOperationException(
                "Seed the authored demo vocabulary before seeding the demo path."
            );

        var version = CurriculumVersion.CreateDraft(
            versionId,
            PathId,
            number,
            "Tiếng Anh hằng ngày",
            ProficiencyLevel.A1
        );
        var lessonChapter = Guid.Parse("4f52ee1f-6235-49c6-8cbd-ba88a065e528");
        var vocabularyChapter = Guid.Parse(
            "62f2937b-b24c-4fea-b998-7f09bead801e"
        );
        version.AddChapter(
            Physical(lessonChapter),
            lessonChapter,
            "Câu và ngữ pháp"
        );
        version.AddChapter(
            Physical(vocabularyChapter),
            vocabularyChapter,
            "Từ vựng đi lại"
        );
        Add("5d6a8626-d82e-4a55-ae9a-ec8ac4e9c3a7", lessonChapter, grammar);
        Add("bb49620b-efe8-4bfa-840a-cd691eef2072", lessonChapter, sentence);
        Add(
            "288a0967-53a7-47d5-a875-b5e9d9acfae0",
            vocabularyChapter,
            CurriculumResource.VocabularyGroup(
                vocabulary.CollectionId,
                vocabulary.GroupId
            )
        );
        version.Publish(
            scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow()
        );
        versions.Add(version);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        Guid Physical(Guid id) =>
            number == 1
                ? id
                : EStudy.Infrastructure.Development.DemoBootstrap.Stable(
                    $"manual-qa-curriculum-v{number}-{id}"
                );

        void Add(string id, Guid chapter, CurriculumResource resource)
        {
            var identity = Guid.Parse(id);
            version.AddItem(
                Physical(chapter),
                Physical(identity),
                identity,
                resource
            );
        }
    }

    private static Guid Id(IConfiguration configuration, string name)
    {
        var key = "DemoCurriculum:" + name;
        return Guid.TryParse(configuration[key], out var id) && id != Guid.Empty
            ? id
            : throw new InvalidOperationException(
                "Set " + key + " to the published content ID."
            );
    }

    private static async Task RequirePublishedLessonAsync(
        StudyDbContext db,
        CurriculumResource resource,
        CancellationToken ct
    )
    {
        var candidates =
            from version in db.CourseVersions
            join publication in db.Set<PublicationWindow>()
                on version.Id equals publication.CourseVersionId
            where
                publication.EndedAt == null
                && version.Id == resource.CourseVersionId
                && version.Status == PublicationStatus.Published
                && version.Level == ProficiencyLevel.A1
            from lesson in version.Lessons
            where lesson.Id == resource.LessonId
            select new { version, lesson };
        var available =
            resource.Kind == CurriculumResourceKind.GrammarLesson
                ? await candidates.AnyAsync(
                    row =>
                        row.version.Topics.Any(topic =>
                            topic.Slug == "grammar"
                        ),
                    ct
                )
                : await candidates.AnyAsync(
                    row =>
                        row.lesson.Blocks.Any(block =>
                            block.SchemaVersion == "typing/1"
                            || block.SchemaVersion == "typing/2"
                            || block.SchemaVersion == QuizExercise.Version
                        ),
                    ct
                );
        if (!available)
            throw new InvalidOperationException(
                "The demo requires an active A1 publication with an exact lesson of the requested kind."
            );
    }
}
