namespace EStudy.Application.Media;

public interface IMediaUploadStager
{
    Task<StagedMediaUpload> StageAsync(
        Stream body,
        string? mime,
        CancellationToken ct
    );
}
