namespace EStudy.Application.Catalog;

public interface IUploadQueries
{
    Task<(bool Valid, int? DurationMs)> InspectAsync(
        string mime,
        byte[] bytes,
        CancellationToken ct
    );
    Task SaveAsync(long id, string mime, byte[] bytes, CancellationToken ct);
    Task<AssetContent?> ReadAsync(long id, CancellationToken ct);
}
