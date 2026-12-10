using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed record TeacherProfileEdit(Guid ExpectedAccountId, Guid? ExpectedRevision, string? DisplayName,
    string? Introduction, string? Specialties, string? Experience, IReadOnlyList<string>? Levels);
public sealed record TeacherProfileCommand(Guid ExpectedAccountId, Guid ExpectedRevision);
public sealed record TeacherProfileDecision(Guid ExpectedAccountId, Guid ExpectedRevision, string Outcome, string? Reason);
public sealed record PublicTeacherProfile(Guid Id, string DisplayName, string Introduction, string Specialties, string Experience,
    IReadOnlyList<string> Levels);
public sealed record TeacherProfileView(Guid Id, Guid Revision, string Status, string DisplayName, string Introduction,
    string Specialties, string Experience, IReadOnlyList<string> Levels, string? ReviewReason, bool Visible,
    PublicTeacherProfile? Approved);
public sealed record TeacherProfilePage<T>(IReadOnlyList<T> Items, int Page, int Total, int PageSize);
public interface ITeacherPublicProfiles
{
    Task<TeacherProfileView?> OwnAsync(CancellationToken ct);
    Task<TeacherProfileView> EditAsync(TeacherProfileEdit input, CancellationToken ct);
    Task<TeacherProfileView> SubmitAsync(TeacherProfileCommand input, CancellationToken ct);
    Task<TeacherProfileView> HideAsync(TeacherProfileCommand input, CancellationToken ct);
    Task<TeacherProfilePage<TeacherProfileView>> QueueAsync(int page, CancellationToken ct);
    Task<TeacherProfileView> DetailAsync(Guid id, CancellationToken ct);
    Task<TeacherProfileView> DecideAsync(Guid id, TeacherProfileDecision input, CancellationToken ct);
    Task<TeacherProfilePage<PublicTeacherProfile>> SearchAsync(string? search, string? level, int page, CancellationToken ct);
    Task<PublicTeacherProfile> PublicAsync(Guid id, CancellationToken ct);
}

public sealed class TeacherPublicProfileUseCases(ITeacherPublicProfiles store)
{
    public Task<TeacherProfileView?> OwnAsync(CancellationToken ct) => store.OwnAsync(ct);
    public Task<TeacherProfileView> EditAsync(TeacherProfileEdit input, CancellationToken ct) => store.EditAsync(input, ct);
    public Task<TeacherProfileView> SubmitAsync(TeacherProfileCommand input, CancellationToken ct) => store.SubmitAsync(input, ct);
    public Task<TeacherProfileView> HideAsync(TeacherProfileCommand input, CancellationToken ct) => store.HideAsync(input, ct);
    public Task<TeacherProfilePage<TeacherProfileView>> QueueAsync(int page, CancellationToken ct) => store.QueueAsync(Page(page), ct);
    public Task<TeacherProfileView> DetailAsync(Guid id, CancellationToken ct) => store.DetailAsync(id, ct);
    public Task<TeacherProfileView> DecideAsync(Guid id, TeacherProfileDecision input, CancellationToken ct) => store.DecideAsync(id, input, ct);
    public Task<TeacherProfilePage<PublicTeacherProfile>> SearchAsync(string? search, string? level, int page, CancellationToken ct)
    {
        search = search?.Trim();
        if (search?.Length > 100 || level is not (null or "" or "A1" or "A2" or "B1" or "B2" or "C1" or "C2"))
            throw new UseCaseException(400, "teacher_profile.invalid_filter", "Invalid search or CEFR filter.");
        return store.SearchAsync(search, level, Page(page), ct);
    }
    public Task<PublicTeacherProfile> PublicAsync(Guid id, CancellationToken ct) => store.PublicAsync(id, ct);
    private static int Page(int page) => page is >= 1 and <= 10000 ? page :
        throw new UseCaseException(400, "teacher_profile.invalid_page", "Invalid page.");
}
