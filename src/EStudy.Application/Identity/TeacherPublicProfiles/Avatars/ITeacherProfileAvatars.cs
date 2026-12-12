using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

public interface ITeacherProfileAvatars
{
    Task<byte[]> CreateThumbnailAsync(
        string? mime,
        long? length,
        Stream body,
        CancellationToken ct
    );
    void Add(Guid avatarId, byte[] bytes);
    Task RemoveUnreferencedAsync(Guid avatarId, CancellationToken ct);
    Task<byte[]?> ReadAsync(Guid avatarId, CancellationToken ct);
    Task<Guid?> ReadApprovedIdAsync(
        TeacherPublicProfile profile,
        CancellationToken ct
    );
    Task<Guid?> ReadPublicIdAsync(Guid profileId, CancellationToken ct);
}
