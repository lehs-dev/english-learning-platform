namespace EStudy.Application.Identity;

public interface ITeacherPublicProfiles
{
    Task<TeacherProfileView?> OwnAsync(CancellationToken ct);
    Task<TeacherProfileSuggestions?> SuggestionsAsync(CancellationToken ct);
    Task<TeacherProfileView> EditAsync(
        TeacherProfileEdit input,
        CancellationToken ct
    );
    Task<TeacherProfileView> SubmitAsync(
        TeacherProfileCommand input,
        CancellationToken ct
    );
    Task<TeacherProfileView> HideAsync(
        TeacherProfileCommand input,
        CancellationToken ct
    );
    Task<TeacherProfilePage<TeacherProfileView>> QueueAsync(
        int page,
        CancellationToken ct
    );
    Task<TeacherProfileView> DetailAsync(Guid id, CancellationToken ct);
    Task<TeacherProfileView> DecideAsync(
        Guid id,
        TeacherProfileDecision input,
        CancellationToken ct
    );
    Task<TeacherProfilePage<PublicTeacherProfile>> SearchAsync(
        string? search,
        string? level,
        int page,
        CancellationToken ct
    );
    Task<PublicTeacherProfile> PublicAsync(Guid id, CancellationToken ct);
    Task<TeacherProfileView> ChangeAvatarAsync(
        TeacherProfileCommand input,
        Stream? body,
        string? mime,
        long? length,
        CancellationToken ct
    );
    Task<byte[]> OwnAvatarAsync(bool approved, CancellationToken ct);
    Task<byte[]> ReviewAvatarAsync(
        Guid id,
        bool approved,
        CancellationToken ct
    );
    Task<byte[]> PublicAvatarAsync(Guid id, CancellationToken ct);
}
