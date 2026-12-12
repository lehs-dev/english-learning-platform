using EStudy.Application.Common;
using EStudy.Application.Media;

namespace EStudy.Infrastructure.Media;

internal sealed class BufferedMediaUploadStager(StudyMediaPolicy policy)
    : IMediaUploadStager
{
    public async Task<StagedMediaUpload> StageAsync(
        Stream body,
        string? mime,
        CancellationToken ct
    )
    {
        var staged = new MemoryStream();
        try
        {
            var buffer = new byte[65536];
            var limit = StudyMediaPolicy.MaxBytes(mime);
            while (true)
            {
                var read = await body.ReadAsync(buffer.AsMemory(), ct);
                if (read == 0)
                    break;
                if (read > limit - staged.Length)
                    throw new UseCaseException(
                        413,
                        "media.too_large",
                        "Media exceeds Development limit."
                    );
                staged.Write(buffer, 0, read);
            }
            if (staged.Length == 0)
                throw new UseCaseException(
                    400,
                    "media.empty",
                    "Media is empty."
                );
            var verified = await policy.VerifyAsync(
                staged,
                mime,
                decode: false,
                ct
            );
            return new(staged, verified);
        }
        catch
        {
            staged.Dispose();
            throw;
        }
    }
}
