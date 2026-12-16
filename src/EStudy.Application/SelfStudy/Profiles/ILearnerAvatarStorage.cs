namespace EStudy.Application.SelfStudy.Profiles;

public interface ILearnerAvatarStorage
{
    Task<byte[]?> ReadAvatarAsync(Guid learner, CancellationToken ct);
    Task UploadAvatarAsync(
        Guid learner,
        ChangeLearnerAvatarRequest change,
        string? contentType,
        long? length,
        Stream body,
        CancellationToken ct
    );
    Task RemoveAvatarAsync(
        Guid learner,
        ChangeLearnerAvatarRequest change,
        CancellationToken ct
    );
}
