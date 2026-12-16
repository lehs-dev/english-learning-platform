using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed class TeacherPublicProfileService(
    TeacherProfileEditorService editor,
    TeacherProfileReviewService review,
    TeacherProfileDirectoryService directory,
    TeacherProfileAvatarService avatars
)
{
    public Task<TeacherProfileView?> OwnAsync(CancellationToken ct) =>
        editor.OwnAsync(ct);

    public Task<TeacherProfileSuggestions?> SuggestionsAsync(
        CancellationToken ct
    ) => editor.SuggestionsAsync(ct);

    public Task<TeacherProfileView> EditAsync(
        TeacherProfileEdit input,
        CancellationToken ct
    ) => editor.EditAsync(input, ct);

    public Task<TeacherProfileView> SubmitAsync(
        TeacherProfileCommand input,
        CancellationToken ct
    ) => editor.SubmitAsync(input, ct);

    public Task<TeacherProfileView> HideAsync(
        TeacherProfileCommand input,
        CancellationToken ct
    ) => editor.HideAsync(input, ct);

    public Task<TeacherProfilePage<TeacherProfileView>> QueueAsync(
        int page,
        CancellationToken ct
    ) => review.QueueAsync(Page(page), ct);

    public Task<TeacherProfileView> DetailAsync(
        Guid id,
        CancellationToken ct
    ) => review.DetailAsync(id, ct);

    public Task<TeacherProfileView> DecideAsync(
        Guid id,
        TeacherProfileDecision input,
        CancellationToken ct
    ) => review.DecideAsync(id, input, ct);

    public Task<TeacherProfilePage<PublicTeacherProfile>> SearchAsync(
        string? search,
        string? level,
        int page,
        CancellationToken ct
    )
    {
        search = search?.Trim();
        if (
            search?.Length > 100
            || level
                is not (
                    null
                    or ""
                    or "A1"
                    or "A2"
                    or "B1"
                    or "B2"
                    or "C1"
                    or "C2"
                )
        )
            throw new UseCaseException(
                400,
                "teacher_profile.invalid_filter",
                "Invalid search or CEFR filter."
            );
        return directory.SearchAsync(search, level, Page(page), ct);
    }

    public Task<PublicTeacherProfile> PublicAsync(
        Guid id,
        CancellationToken ct
    ) => directory.PublicAsync(id, ct);

    public Task<TeacherProfileView> ChangeAvatarAsync(
        TeacherProfileCommand input,
        Stream? body,
        string? mime,
        long? length,
        CancellationToken ct
    ) => avatars.ChangeAvatarAsync(input, body, mime, length, ct);

    public Task<byte[]> OwnAvatarAsync(bool approved, CancellationToken ct) =>
        avatars.OwnAvatarAsync(approved, ct);

    public Task<byte[]> ReviewAvatarAsync(
        Guid id,
        bool approved,
        CancellationToken ct
    ) => avatars.ReviewAvatarAsync(id, approved, ct);

    public Task<byte[]> PublicAvatarAsync(Guid id, CancellationToken ct) =>
        avatars.PublicAvatarAsync(id, ct);

    private static int Page(int page) =>
        page is >= 1 and <= 10000
            ? page
            : throw new UseCaseException(
                400,
                "teacher_profile.invalid_page",
                "Invalid page."
            );
}
