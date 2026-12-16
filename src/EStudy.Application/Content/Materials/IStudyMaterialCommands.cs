namespace EStudy.Application.Content.Materials;

public interface IStudyMaterialCommands
{
    Task<StudyMaterialDetailResponse> SaveDraftAsync(
        Guid actorId,
        SaveStudyMaterialRequest input,
        CancellationToken ct
    );
    Task<StudyMaterialDetailResponse> SetPublicationAsync(
        Guid actorId,
        ChangeStudyMaterialStateRequest input,
        bool archive,
        CancellationToken ct
    );
}
