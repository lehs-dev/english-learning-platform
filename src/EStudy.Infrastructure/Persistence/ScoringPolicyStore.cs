using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Common;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class ScoringPolicyStore(
    StudyDbContext db,
    GovernanceAuthority authority,
    TimeProvider clock
) : IScoringPolicies
{
    private const int PageSize = 20;

    public async Task<ScoringPolicyPage> ListAsync(
        int page,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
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
        var rows = db.Set<ScoringPolicyVersion>().AsNoTracking();
        var active = await rows.SingleAsync(
            p => p.Status == ScoringPolicyStatus.Active,
            ct
        );
        var items = await rows.OrderByDescending(p => p.VersionNumber)
            .Skip((page - 1) * PageSize)
            .Take(PageSize + 1)
            .ToListAsync(ct);
        await tx.CommitAsync(ct);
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
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await authority.RequireAsync(
            Permissions.ConfigureSystem,
            true,
            true,
            ct
        );
        if (actor.UserId != command.AccountId)
            throw GovernanceAuthority.Denied();
        await ScoringPolicyLock.AcquireAsync(db, true, ct);
        var rows = db.Set<ScoringPolicyVersion>();
        var now = clock.GetUtcNow();
        ScoringPolicyVersion policy;
        Guid? prior = null;
        Guid? oldRevision = null;
        try
        {
            if (operation == "create")
            {
                var next = checked(
                    await rows.MaxAsync(p => p.VersionNumber, ct) + 1
                );
                policy = ScoringPolicyVersion.Create(
                    actor.UserId,
                    next,
                    command.Threshold!.Value,
                    now
                );
                rows.Add(policy);
            }
            else
            {
                policy = await rows.SingleOrDefaultAsync(p => p.Id == id, ct)
                    ?? throw new UseCaseException(
                        404,
                        "policy.not_found",
                        "Policy not found."
                    );
                if (policy.Revision != command.Revision)
                    throw Stale();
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
                        var active = await rows.SingleAsync(
                            p => p.Status == ScoringPolicyStatus.Active,
                            ct
                        );
                        if (
                            active.Id != command.ExpectedActiveId
                            || active.Revision != command.ExpectedActiveRevision
                        )
                            throw Stale();
                        if (policy.Status != ScoringPolicyStatus.Approved)
                            throw new DomainException(
                                "policy.invalid_transition",
                                "Only approved policies can activate."
                            );
                        prior = active.Id;
                        active.Retire(now);
                        // Release the filtered unique key first, inside the same transaction.
                        await db.SaveChangesAsync(ct);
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
            db.Set<GovernanceAuditLog>()
                .Add(
                    new(
                        actor.UserId,
                        "policy.scoring." + operation,
                        "PolicyVersion",
                        policy.Id,
                        now,
                        policy.Revision,
                        new
                        {
                            policy.VersionNumber,
                            expectedRevision = oldRevision,
                            previousActiveId = prior,
                            policy.PassThreshold,
                            command.Reason,
                        }
                    )
                );
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DomainException ex)
        {
            throw new UseCaseException(409, ex.Code, ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Stale();
        }
        return View(policy);
    }

    private static UseCaseException Stale() =>
        new(409, "policy.stale_revision", "Refresh the policy and retry.");

    private static ScoringPolicyView View(ScoringPolicyVersion p) =>
        new(
            p.Id,
            p.VersionNumber,
            p.PolicyType,
            p.SchemaVersion,
            new(p.PassThreshold),
            p.Status.ToString(),
            p.Revision,
            p.CreatedAt,
            p.ApprovedAt,
            p.EffectiveAt,
            p.RetiredAt
        );
}
