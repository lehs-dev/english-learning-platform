using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed class ScoringPolicyService(
    IScoringPolicyStore store,
    IAuthorizationContext authorization,
    AccountGovernanceAuthority authority,
    TimeProvider clock
)
{
    private const int PageSize = 20;

    public async Task<ScoringPolicyPage> ListAsync(
        int page,
        CancellationToken ct
    )
    {
        await using var transaction = await authorization.BeginAsync(ct);
        await authority.RequireAsync(
            Permissions.ConfigureSystem,
            true,
            false,
            ct
        );
        if (page is < 1 or > 10000)
            throw new UseCaseException(
                400,
                "policy.invalid_page",
                "Invalid page."
            );
        var active = await store.ReadActiveAsync(ct);
        var items = await store.ReadPageAsync(page, PageSize, ct);
        await transaction.CommitAsync(ct);
        return new(
            View(active),
            items.Take(PageSize).Select(View).ToArray(),
            page,
            items.Count > PageSize
        );
    }

    public async Task<ScoringPolicyView> ChangeAsync(
        string operation,
        Guid? id,
        ScoringPolicyCommand command,
        CancellationToken ct
    )
    {
        await using var transaction = await authorization.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ConfigureSystem,
            true,
            true,
            ct
        );
        if (actor.UserId != command.AccountId)
            throw AccountGovernanceAuthority.Denied();
        await store.AcquireWriteAsync(ct);
        var now = clock.GetUtcNow();
        ScoringPolicyVersion policy;
        Guid? prior = null;
        Guid? oldRevision = null;
        try
        {
            if (operation == "create")
            {
                var next = checked(
                    await store.MaximumVersionNumberAsync(ct) + 1
                );
                policy = ScoringPolicyVersion.Create(
                    actor.UserId,
                    next,
                    command.Threshold!.Value,
                    now
                );
                store.Add(policy);
            }
            else
            {
                policy = await store.LoadAsync(id, ct)
                    ?? throw new UseCaseException(
                        404,
                        "policy.not_found",
                        "Policy not found."
                    );
                if (policy.Revision != command.Revision)
                    throw ScoringPolicyErrors.Stale();
                oldRevision = policy.Revision;
                switch (operation)
                {
                    case "edit":
                        policy.Edit(command.Threshold!.Value);
                        break;
                    case "approve":
                        policy.Approve(actor.UserId, now);
                        break;
                    case "activate":
                        var active = await store.LoadActiveAsync(ct);
                        if (
                            active.Id != command.ExpectedActiveId
                            || active.Revision != command.ExpectedActiveRevision
                        )
                            throw ScoringPolicyErrors.Stale();
                        if (policy.Status != ScoringPolicyStatus.Approved)
                            throw new DomainException(
                                "policy.invalid_transition",
                                "Only approved policies can activate."
                            );
                        prior = active.Id;
                        active.Retire(now);
                        // Flush the old filtered unique key before activating its successor in this transaction.
                        await store.SaveAsync(ct);
                        policy.Activate(now);
                        break;
                    default:
                        throw new UseCaseException(
                            400,
                            "policy.invalid_operation",
                            "Invalid policy operation."
                        );
                }
            }
            store.AddAudit(
                new(
                    actor.UserId,
                    operation,
                    policy,
                    now,
                    oldRevision,
                    prior,
                    command.Reason
                )
            );
            await store.SaveAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DomainException error)
        {
            throw new UseCaseException(409, error.Code, error.Message);
        }
        return View(policy);
    }

    private static ScoringPolicyView View(ScoringPolicyVersion policy) =>
        new(
            policy.Id,
            policy.VersionNumber,
            policy.PolicyType,
            policy.SchemaVersion,
            new(policy.PassThreshold),
            policy.Status.ToString(),
            policy.Revision,
            policy.CreatedAt,
            policy.ApprovedAt,
            policy.EffectiveAt,
            policy.RetiredAt
        );
}
