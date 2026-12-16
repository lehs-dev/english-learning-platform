namespace EStudy.Application.Media;

public interface IMediaVerifier
{
    Task<VerifiedMedia> VerifyAsync(
        Stream bytes,
        string mime,
        bool decode,
        CancellationToken ct
    );
}
