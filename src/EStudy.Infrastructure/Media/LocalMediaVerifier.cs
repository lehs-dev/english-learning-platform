using EStudy.Application.Media;

namespace EStudy.Infrastructure.Media;

internal sealed class LocalMediaVerifier : IMediaVerifier
{
    public Task<VerifiedMedia> VerifyAsync(
        Stream bytes,
        string mime,
        bool decode,
        CancellationToken ct
    ) =>
        MediaValidation.VerifyAsync(
            bytes,
            mime,
            StudyMediaPolicy.MaxBytes(mime),
            StudyMediaPolicy.Mimes,
            new LocalMediaInspector(mime, decode),
            ct
        );
}
