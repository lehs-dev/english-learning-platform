namespace EStudy.Application.Identity.Profiles;

public interface IWorkspaceStore
{
    Task ChangeAsync(
        Guid actor,
        string destination,
        byte[] stamp,
        CancellationToken ct
    );
    Task<bool> HasOptedInAsync(Guid actor, CancellationToken ct);
}
