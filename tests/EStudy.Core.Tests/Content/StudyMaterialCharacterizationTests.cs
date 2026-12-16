using EStudy.Application.Content.Materials;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Common;
using EStudy.Domain.SelfStudy.Materials;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Content;

internal static class StudyMaterialCharacterizationTests
{
    private static readonly Actor Administrator = new(
        Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        new HashSet<string>
        {
            Permissions.AdminAccess,
            Permissions.Publish,
            Permissions.Unpublish,
        },
        "Admin"
    );
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Study-material characterization",
            (
                "Reviewers can read materials without editing, and archived modes remain pinned",
                MaterialReads
            ),
            (
                "Creating a material is idempotent only for the same normalized content",
                DraftRequestIdentity
            ),
            (
                "Publication and archiving preserve version, draft and audit transitions",
                PublicationLifecycle
            ),
            (
                "Material commands reject stale revisions and unauthorized actors",
                RevisionAndAuthorization
            ),
            (
                "Vocabulary publication retains stable entry IDs and rejects spelling changes",
                VocabularyIdentity
            ),
            (
                "Vocabulary duplicates and changed published video media are rejected",
                ContentConstraints
            ),
            (
                "Failed material writes dispose the transaction without publishing",
                FailedWrite
            )
        );

    private static (
        StudyMaterialCommandService Service,
        InMemoryStudyMaterials Store,
        TestIdentity Identity
    ) Create()
    {
        var store = new InMemoryStudyMaterials();
        var identity = new TestIdentity(Administrator);
        return (
            new(store, store, store, identity, new TestClock(Now)),
            store,
            identity
        );
    }

    private static StudyMaterialContent TypingContent(
        string title = "Example"
    ) => new(title, "A1", Pairs: [new("Hello", "Xin chào")]);

    private static SaveStudyMaterialRequest Draft(
        string module = "Typing",
        StudyMaterialContent? content = null
    ) => new(null, module, null, Guid.NewGuid(), content ?? TypingContent());

    private static async Task DraftRequestIdentity()
    {
        var (service, store, _) = Create();
        var request = Draft();
        var first = await service.SaveDraftAsync(
            Administrator.Id,
            request,
            default
        );
        var replay = await service.SaveDraftAsync(
            Administrator.Id,
            request,
            default
        );
        Equal(first.Item.Revision, replay.Item.Revision);
        Equal(
            "go-cau/kho-chung/" + request.RequestId!.Value.ToString("N"),
            first.Item.Id
        );
        Equal("Ngân hàng câu chung", first.Data.Topic);
        Equal(1, store.Count);
        Equal(1, store.Writes);
        Equal(1, store.Commits);
        await UseCaseErrorAsync(409, "academic.material_changed", () =>
            service.SaveDraftAsync(
                Administrator.Id,
                request with
                {
                    Data = TypingContent("Changed"),
                },
                default
            )
        );
    }

    private static async Task MaterialReads()
    {
        var (commands, store, _) = Create();
        var queries = new StudyMaterialQueryService(store, store, store);
        var reviewer = Administrator with
        {
            Permissions = new HashSet<string>
            {
                Permissions.AdminAccess,
                Permissions.Review,
            },
        };
        var unauthorized = reviewer with { AccountKind = "Teacher" };
        await UseCaseErrorAsync(403, "academic.material_denied", () =>
            queries.ListAsync(unauthorized, default)
        );
        await UseCaseErrorAsync(403, "academic.material_denied", () =>
            queries.DetailAsync(unauthorized, null, default)
        );
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            queries.DetailAsync(reviewer, "", default)
        );
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            queries.LearnerLessonsAsync(Guid.NewGuid(), "Vocabulary", default)
        );
        var draft = await commands.SaveDraftAsync(
            Administrator.Id,
            Draft(),
            default
        );
        var list = await queries.ListAsync(reviewer, default);
        Equal(false, list.CanEdit);
        Equal(false, list.CanArchive);
        Equal(draft.Item, list.Items.Single());
        var detail = await queries.DetailAsync(
            reviewer,
            draft.Item.Id,
            default
        );
        Equal(draft.Item, detail.Item);
        var learner = Guid.NewGuid();
        Task<IReadOnlyList<LearnerLesson>> Lessons() =>
            queries.LearnerLessonsAsync(learner, "Typing", default);
        Equal(0, (await Lessons()).Count);
        var published = await commands.SetPublicationAsync(
            Administrator.Id,
            new(draft.Item.Id, draft.Item.Revision),
            false,
            default
        );
        var lesson = (await Lessons()).Single();
        Equal(false, lesson.IsArchived);
        await commands.SetPublicationAsync(
            Administrator.Id,
            new(published.Item.Id, published.Item.Revision),
            true,
            default
        );
        Equal(0, (await Lessons()).Count);
        store.PinnedModes[draft.Item.Id] = [lesson.Modes.First()];
        var archived = (await Lessons()).Single();
        Equal(true, archived.IsArchived);
        Equal(lesson.Modes.First(), archived.Modes.Single());
        Equal(true, archived.Practice is null);
    }

    private static async Task PublicationLifecycle()
    {
        var (service, store, _) = Create();
        var draft = await service.SaveDraftAsync(
            Administrator.Id,
            Draft(),
            default
        );
        var published = await service.SetPublicationAsync(
            Administrator.Id,
            new(draft.Item.Id, draft.Item.Revision),
            false,
            default
        );
        Equal("Published", published.Item.Status);
        Equal(false, published.Item.HasDraft);
        var state = await store.FindAsync(draft.Item.Id, default);
        Equal(1, state!.Version);
        Equal(StudyMaterialChange.Published, store.Audits.Last().Change);
        var replay = await service.SetPublicationAsync(
            Administrator.Id,
            new(published.Item.Id, published.Item.Revision),
            false,
            default
        );
        Equal(published.Item.Revision, replay.Item.Revision);
        Equal(2, store.Commits);
        var archived = await service.SetPublicationAsync(
            Administrator.Id,
            new(published.Item.Id, published.Item.Revision),
            true,
            default
        );
        Equal("Archived", archived.Item.Status);
        var restored = await service.SetPublicationAsync(
            Administrator.Id,
            new(archived.Item.Id, archived.Item.Revision),
            false,
            default
        );
        Equal("Published", restored.Item.Status);
        Equal(1, (await store.FindAsync(restored.Item.Id, default))!.Version);
    }

    private static async Task RevisionAndAuthorization()
    {
        var (service, store, identity) = Create();
        var draft = await service.SaveDraftAsync(
            Administrator.Id,
            Draft(),
            default
        );
        await UseCaseErrorAsync(409, "academic.material_changed", () =>
            service.SetPublicationAsync(
                Administrator.Id,
                new(draft.Item.Id, Guid.NewGuid()),
                false,
                default
            )
        );
        identity.Current = Administrator with { AccountKind = "Teacher" };
        await UseCaseErrorAsync(403, "academic.material_denied", () =>
            service.SaveDraftAsync(Administrator.Id, Draft(), default)
        );
        Equal(1, store.Writes);
        Equal(true, store.LastTransaction!.Disposed);
        Equal(false, store.LastTransaction.Committed);
    }

    private static async Task VocabularyIdentity()
    {
        var (service, store, _) = Create();
        var content = new StudyMaterialContent(
            "hello",
            "A1",
            Word: new("hello", "xin chào", null, null, null, null)
        );
        var draft = await service.SaveDraftAsync(
            Administrator.Id,
            Draft("Vocabulary", content),
            default
        );
        var published = await service.SetPublicationAsync(
            Administrator.Id,
            new(draft.Item.Id, draft.Item.Revision),
            false,
            default
        );
        var state = await store.FindAsync(published.Item.Id, default);
        Equal(
            StableIdentifier.Create("academic-word:" + published.Item.Id),
            state!.VocabularyEntryId
        );
        Equal(1, store.VocabularyCount);
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            service.SaveDraftAsync(
                Administrator.Id,
                new(
                    published.Item.Id,
                    "Vocabulary",
                    published.Item.Revision,
                    null,
                    content with
                    {
                        Word = content.Word! with { Term = "greetings" },
                    }
                ),
                default
            )
        );
    }

    private static async Task ContentConstraints()
    {
        var (service, store, _) = Create();
        store.AdditionalTerms.Add("hello");
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            service.SaveDraftAsync(
                Administrator.Id,
                Draft(
                    "Vocabulary",
                    new(
                        "HELLO",
                        "A1",
                        Word: new("HELLO", "xin chào", null, null, null, null)
                    )
                ),
                default
            )
        );
        var original = new StudyMaterial(
            "video/example",
            "Video",
            TypingContent() with
            {
                MediaKey = "original",
            }
        );
        store.Originals.Add(original.Id, original);
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            service.SaveDraftAsync(
                Administrator.Id,
                new(
                    original.Id,
                    "Video",
                    null,
                    null,
                    original.Data with
                    {
                        MediaKey = "different",
                    }
                ),
                default
            )
        );
        Equal(0, store.Writes);
    }

    private static async Task FailedWrite()
    {
        var (service, store, _) = Create();
        store.FailSave = true;
        await ThrowsAsync<IOException>(() =>
            service.SaveDraftAsync(Administrator.Id, Draft(), default)
        );
        Equal(0, store.Count);
        Equal(0, store.Commits);
        Equal(true, store.LastTransaction!.Disposed);
        Equal(false, store.LastTransaction.Committed);
    }
}
