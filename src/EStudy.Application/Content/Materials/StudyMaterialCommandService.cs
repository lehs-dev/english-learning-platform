using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Retention;
using EStudy.Domain.Common;
using EStudy.Domain.Retention;
using EStudy.Domain.SelfStudy.Materials;
using static EStudy.Application.Content.Materials.StudyMaterialContentCodec;
using static EStudy.Application.Content.Materials.StudyMaterialErrors;
using static EStudy.Application.Content.Materials.StudyMaterialProjection;

namespace EStudy.Application.Content.Materials;

public sealed class StudyMaterialCommandService(
    IStudyMaterialPersistence persistence,
    IStudyMaterialCatalog catalog,
    IStudyMaterialVocabularyStore vocabulary,
    IIdentityAccess identity,
    TimeProvider clock
) : IStudyMaterialCommands
{
    public async Task<StudyMaterialDetailResponse> SaveDraftAsync(
        Guid actorId,
        SaveStudyMaterialRequest request,
        CancellationToken ct
    )
    {
        await using var tx = await persistence.BeginAsync(ct);
        await RequireAdministratorAsync(actorId, Permissions.Publish, ct);
        var isCreating = request.Id is null;
        var id = isCreating
            ? NewId(request.Module, request.RequestId)
            : ValidateId(request.Id);
        var originalMaterial = await catalog.FindOriginalAsync(id, ct);
        var materialState = await persistence.FindAsync(id, ct);
        if (!isCreating && materialState is null && originalMaterial is null)
            throw Missing();
        var module = materialState?.Module
            ?? originalMaterial?.Module
            ?? request.Module!;
        var content = StudyMaterialNormalizer.Normalize(
            module,
            request.Data ?? throw Invalid("Nhập nội dung học liệu.")
        );
        var published = Decode(materialState?.PublishedJson)
            ?? originalMaterial?.Data;
        if (
            module == "Video"
            && published?.MediaKey is { } mediaKey
            && mediaKey != content.MediaKey
        )
            throw Invalid(
                "Video đã công bố phải giữ tệp gốc để các phiên đang học phát đúng đoạn."
            );
        if (module == "Typing" && content.Topic is null)
            content = content with { Topic = "Ngân hàng câu chung" };
        if (module == "Vocabulary")
            await RequireUniqueWordAsync(
                id,
                content.Word!.Term!,
                published?.Word?.Term,
                ct
            );
        var payload = Encode(content);
        if (isCreating && materialState is not null)
        {
            if (
                materialState.DraftJson == payload
                || materialState.PublishedJson == payload
            )
                return Detail(originalMaterial, materialState);
            throw Changed();
        }
        RequireRevision(request.Revision, materialState);
        if (materialState?.DraftJson == payload)
            return Detail(originalMaterial, materialState);

        materialState ??= CreateMaterialState(id, module, originalMaterial);
        materialState.DraftJson = payload;
        await CommitMaterialChangeAsync(
            actorId,
            StudyMaterialChange.DraftSaved,
            materialState,
            content.Title!,
            tx,
            ct
        );
        return Detail(originalMaterial, materialState);
    }

    public async Task<StudyMaterialDetailResponse> SetPublicationAsync(
        Guid actorId,
        ChangeStudyMaterialStateRequest request,
        bool archive,
        CancellationToken ct
    )
    {
        var id = ValidateId(request.Id);
        await using var tx = await persistence.BeginAsync(ct);
        await RequireAdministratorAsync(
            actorId,
            archive ? Permissions.Unpublish : Permissions.Publish,
            ct
        );
        var originalMaterial = await catalog.FindOriginalAsync(id, ct);
        var materialState = await persistence.FindAsync(id, ct);
        RequireRevision(request.Revision, materialState);
        if (materialState is null && originalMaterial is null)
            throw Missing();

        var module = materialState?.Module ?? originalMaterial!.Module;
        var published = Decode(materialState?.PublishedJson)
            ?? originalMaterial?.Data;
        var draft = Decode(materialState?.DraftJson);
        var content = archive ? published ?? draft : draft ?? published;
        if (content is null)
            throw Invalid("Học liệu chưa có nội dung.");
        if (
            archive && materialState?.IsArchived == true
            || !archive && materialState?.IsArchived != true && draft is null
        )
            return Detail(originalMaterial, materialState);
        materialState ??= CreateMaterialState(id, module, originalMaterial);
        if (!archive && materialState.DraftJson is not null)
        {
            StudyMaterialPublicationPolicy.RequirePublishable(
                new(id, module, content),
                catalog.Videos
            );
            if (module == "Vocabulary")
            {
                await RequireUniqueWordAsync(
                    id,
                    content.Word!.Term!,
                    published?.Word?.Term,
                    ct
                );
                await PublishWordAsync(materialState, content.Word, ct);
            }
            materialState.PublishedJson = materialState.DraftJson;
            materialState.DraftJson = null;
            materialState.Version++;
        }

        if (archive && module == "Vocabulary" && published is not null)
            materialState.PublishedJson ??= Encode(published);
        materialState.IsArchived = archive;
        await CommitMaterialChangeAsync(
            actorId,
            archive
                ? StudyMaterialChange.Archived
                : StudyMaterialChange.Published,
            materialState,
            content.Title!,
            tx,
            ct
        );
        return Detail(originalMaterial, materialState);
    }

    private async Task PublishWordAsync(
        StudyMaterialState materialState,
        StudyWordContent definition,
        CancellationToken ct
    )
    {
        var revision = Guid.NewGuid();
        if (materialState.VocabularyEntryId is not Guid id)
        {
            id = StableIdentifier.Create("academic-word:" + materialState.Id);
            materialState.VocabularyEntryId = id;
            vocabulary.Add(
                VocabularyEntry.Create(
                    id,
                    "en",
                    VocabularyCatalogIdentity.ManagedSense,
                    definition.Term!,
                    definition.Meaning!,
                    VocabularyCatalogIdentity.ManagedSource,
                    VocabularyCatalogIdentity.AuthoredLicense,
                    "EStudy",
                    "Biên soạn trong cổng quản trị EStudy.",
                    revision,
                    definition.Ipa,
                    definition.PartOfSpeech,
                    definition.Example
                )
            );
            return;
        }
        var entry = await vocabulary.FindAsync(id, ct) ?? throw Missing();
        entry.ReviseDefinition(
            definition.Meaning!,
            definition.Ipa,
            definition.PartOfSpeech,
            definition.Example,
            revision
        );
    }

    private async Task RequireUniqueWordAsync(
        string id,
        string term,
        string? publishedTerm,
        CancellationToken ct
    )
    {
        var normalized = VocabularyEntry.NormalizeTerm(term);
        if (publishedTerm is not null && term != publishedTerm)
            throw Invalid(
                "Từ đã công bố phải giữ nguyên cách viết để giữ thẻ ôn đã lưu."
            );
        var existing = (await catalog.ReadOriginalWordsAsync(ct)).Any(word =>
            WordKey(word.Id) != id
            && VocabularyEntry.NormalizeTerm(word.En) == normalized
        );
        var custom = await persistence.ReadOtherVocabularyTermsAsync(id, ct);
        if (
            existing
            || custom.Any(other =>
                VocabularyEntry.NormalizeTerm(other) == normalized
            )
        )
            throw Invalid("Từ này đã có trong kho học liệu.");
    }

    private async Task RequireAdministratorAsync(
        Guid actorId,
        string permission,
        CancellationToken ct
    )
    {
        var actor = await identity.GetActorAsync(actorId, ct);
        if (
            actor?.AccountKind != "Admin"
            || !actor.Has(Permissions.AdminAccess)
            || !actor.Has(permission)
        )
            throw Denied();
    }

    private static string NewId(string? module, Guid? request)
    {
        if (request is null || request == Guid.Empty)
            throw Invalid("Thiếu mã yêu cầu tạo học liệu.");
        var prefix = module switch
        {
            "Typing" => "go-cau/kho-chung/",
            "Vocabulary" => "tu-vung/word-",
            "Grammar" => "ngu-phap/",
            "Pronunciation" => "phat-am/",
            "Reading" => "luyen-dich-thuat/bai-doc/",
            "Video" => "video/",
            _ => throw Invalid("Chọn một nhóm học liệu hợp lệ."),
        };
        return prefix + request.Value.ToString("N");
    }

    private static string ValidateId(string? id) =>
        id is { Length: > 0 and <= 240 } && !id.Any(char.IsControl)
            ? id
            : throw Invalid("Mã học liệu không hợp lệ.");

    private static void RequireRevision(
        Guid? expected,
        StudyMaterialState? materialState
    )
    {
        if (expected != materialState?.Revision)
            throw Changed();
    }

    private static string WordKey(string id) => "tu-vung/" + id;

    private static StudyMaterialState CreateMaterialState(
        string id,
        string module,
        StudyMaterial? originalMaterial
    ) =>
        new()
        {
            Id = id,
            Module = module,
            Version = originalMaterial is null ? 0 : 1,
            VocabularyEntryId = originalMaterial?.VocabularyEntryId,
        };

    private async Task CommitMaterialChangeAsync(
        Guid actorId,
        StudyMaterialChange change,
        StudyMaterialState materialState,
        string title,
        IApplicationTransaction transaction,
        CancellationToken ct
    )
    {
        materialState.Revision = Guid.NewGuid();
        materialState.UpdatedAt = clock.GetUtcNow();
        await persistence.SaveAsync(
            materialState,
            new(actorId, change, title),
            ct
        );
        await transaction.CommitAsync(ct);
    }
}
