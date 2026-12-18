using EStudy.Application.Common;
using EStudy.Domain.Identity.Profiles;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.Platform;

internal sealed class PlatformSession(PlatformDbContext db, TimeProvider time)
    : IPlatformSession
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        db.Database.CurrentTransaction != null
            ? new JoinedTransaction()
            : new PlatformTransaction(
                db,
                await db.Database.BeginTransactionAsync(ct)
            );

    public bool IsDeadlock(Exception error) =>
        db.Database.CurrentTransaction == null
        && (
            error is UseCaseException { Code: "platform.deadlock" }
            || error.GetBaseException()
                is SqlException { Number: 1205 or 51101 }
        );

    public async Task LockAsync(string resource, CancellationToken ct)
    {
        if (
            db.Database.CurrentTransaction == null
            || string.IsNullOrWhiteSpace(resource)
            || resource.Length > 255
        )
            throw new InvalidOperationException(
                "An active transaction and a valid lock resource are required."
            );
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive',
                     @LockOwner='Transaction', @LockTimeout=10000;
                IF @result = -3 THROW 51101, 'Deadlock victim', 1;
                IF @result < 0 THROW 51100, 'Resource busy', 1;
                """,
                ct
            );
        }
        catch (SqlException e) when (e.Number == 51100)
        {
            throw new UseCaseException(
                409,
                "platform.busy",
                "Concurrent operation. Retry the complete command."
            );
        }
    }

    public async Task RequireAsync(
        Guid actorId,
        string permission,
        CancellationToken ct
    )
    {
        var now = time.GetUtcNow();
        if (
            actorId == Guid.Empty
            || !await db
                .Database.SqlQuery<int>(
                    $"""
                    SELECT 1 AS [Value] FROM app.vRolePermissions AS r WITH (HOLDLOCK)
                    JOIN dbo.AspNetUsers AS u WITH (HOLDLOCK) ON u.Id=r.UserId
                    WHERE r.UserId={actorId} AND r.PermissionCode={permission}
                      AND (u.LockoutEnabled=0 OR u.LockoutEnd IS NULL OR u.LockoutEnd<={now})
                    """
                )
                .AnyAsync(ct)
        )
            throw new UseCaseException(
                403,
                "platform.forbidden",
                "Your account does not have this permission."
            );
    }

    public void Audit(
        Guid actorId,
        string action,
        string target,
        string key,
        string? reason,
        DateTime utc
    ) => db.Add(AuditEvent.Record(actorId, action, target, key, reason, utc));

    public async Task SaveAsync(CancellationToken ct)
    {
        if (db.Database.CurrentTransaction == null)
            throw new InvalidOperationException(
                "Platform writes require a transaction."
            );
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new UseCaseException(
                409,
                "platform.stale",
                "The record changed. Refresh it and try again."
            );
        }
        catch (DbUpdateException e)
            when (e.GetBaseException() is SqlException sql
                && Conflict(sql.Number) != null
            )
        {
            throw new UseCaseException(
                409,
                Conflict(sql.Number)!,
                "The current data conflicts with this change."
            );
        }
    }

    private static string? Conflict(int number) =>
        number switch
        {
            2601 or 2627 => "platform.duplicate",
            547 => "platform.constraint",
            1205 => "platform.deadlock",
            51010 => "catalog.topic_cycle",
            51011 => "social.not_friends",
            51012 or 51013 or 51024 => "planning.task_conflict",
            51014 or 51015 or 51016 or 51025 or 51026 or 51027 or 51028 =>
                "xp.invalid_grant",
            >= 51017 and <= 51019 => "catalog.path_immutable",
            51020 or 51040 or 51041 => "classroom.invalid_review",
            51021 or 51029 or 51038 => "planning.day_conflict",
            51022 or 51023 => "lexicon.invalid_audio",
            >= 51030 and <= 51032 => "profile.invalid_role",
            51033 => "teacher.invalid_decision",
            51034 => "learner.inactive",
            51035 => "planning.invalid_path",
            51036 or 51037 => "cards.inactive",
            51042 => "catalog.lesson_scope",
            51043 or 51044 or 51045 or 51047 => "catalog.frozen",
            51046 => "classroom.invalid_state",
            51048 or 51049 => "catalog.publish_denied",
            51050 => "classroom.join_denied",
            51051 => "attempt.inaccessible",
            51052 or 51053 or 51054 or 51055 or 51056 =>
                "attempt.invalid_transition",
            _ => null,
        };
}
