using EStudy.Application.SelfStudy;

namespace EStudy.Application.Identity.Accounts.Profiles;

public sealed class AccountProfileService(
    IAccountProfileStore profiles,
    IAccountUnitOfWork unitOfWork,
    IIdentityAccess identity,
    TimeProvider clock
) : IAccountProfile
{
    public async Task<AccountProfileResponse> AccountAsync(
        Guid id,
        CancellationToken ct
    ) => await profiles.FindAsync(id, ct) ?? throw AccountErrors.InvalidLogin();

    public async Task RenameAsync(
        Guid id,
        ChangeDisplayNameRequest input,
        CancellationToken ct
    )
    {
        var name = input.Name?.Trim();
        if (name is not { Length: >= 2 and <= 40 } || name.Any(char.IsControl))
            throw SelfStudyErrors.Invalid(
                "Tên hiển thị phải có từ 2 đến 40 ký tự."
            );
        await using var transaction = await unitOfWork.BeginAsync(ct);
        if (
            await identity.GetActorAsync(id, ct)
            is not { AccountKind: "Teacher" or "Admin" }
        )
            throw AccountErrors.InvalidLogin();
        if (!await profiles.RenameAsync(id, name, clock.GetUtcNow(), ct))
            throw AccountErrors.InvalidLogin();
        await unitOfWork.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
