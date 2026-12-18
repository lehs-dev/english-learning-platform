using EStudy.Application.Identity;

namespace EStudy.Application.Identity.V2;

public interface IGoogleIdentity
{
    Task<Guid?> LinkedAsync(string subject);
    Task<Guid?> AccountAsync(string email);
    Task StageAsync(string hash, GoogleProof proof, CancellationToken ct);
    Task<GoogleProof?> TakeAsync(string hash, CancellationToken ct);
    Task AttachAsync(Guid id, string subject);
    Task<Guid> CreateAsync(
        GoogleProof proof,
        string handle,
        string name,
        CancellationToken ct
    );
}
