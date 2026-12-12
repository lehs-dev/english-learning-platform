using System.Security.Cryptography;
using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.SelfStudy;
using EStudy.Domain.Common;
using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy;

/// <summary>Coordinates session commands; state transitions and scoring belong to the domain.</summary>
public sealed class StudySessionService(
    IStudySessionStore sessions,
    IStudyActivitySource activities,
    IStudyCompletionRewards rewards,
    IStudyVocabularyReviews reviews,
    IStudySessionTransactions transactions,
    TimeProvider clock
)
{
    private static readonly JsonSerializerOptions FingerprintJson = new(
        JsonSerializerDefaults.Web
    );

    public async Task<StudySessionResponse> StartAsync(
        Guid learnerId,
        StartStudySessionRequest request,
        CancellationToken ct
    )
    {
        if (
            string.IsNullOrWhiteSpace(request.ActivityId)
            || request.ActivityId.Length > 240
            || request.Intent is not (null or "Study" or "Practice" or "Test")
        )
            throw SelfStudyErrors.Invalid("Phiên học chưa hợp lệ.");

        var intent = request.Intent ?? "Study";
        await using var transaction = await transactions.BeginAsync(
            learnerId,
            ct
        );
        await activities.RequireReadyLearnerAsync(learnerId, ct);
        var now = clock.GetUtcNow();
        if (request.RetrySessionId is null && request.Resume != false)
        {
            var resumed = await sessions.FindInProgressAsync(
                learnerId,
                request.ActivityId,
                request.Mode,
                intent,
                ct
            );
            if (resumed is not null)
                return StudySessionProjection.Project(resumed);
        }

        try
        {
            StudyActivityDefinition activity;
            if (request.RetrySessionId is { } retryId)
            {
                var previous = await sessions.FindOwnedAsync(
                    learnerId,
                    retryId,
                    ct
                ) ?? throw SelfStudyErrors.Missing();
                activity = previous.RetryActivity(retryId);
                intent = "Practice";
            }
            else
                activity = await activities.ResolveAsync(
                    learnerId,
                    request,
                    now,
                    ct
                );

            var session = SelfStudySession.Start(
                activity,
                intent,
                request.RetrySessionId.HasValue,
                now
            );
            if (session.Status == "Completed")
                await rewards.GrantAsync(learnerId, session, now, ct);
            await sessions.InsertAsync(learnerId, session, now, ct);
            await transaction.CommitAsync(ct);
            return StudySessionProjection.Project(session);
        }
        catch (DomainException error)
        {
            throw FromDomain(error);
        }
    }

    public async Task<StudySessionUpdateResponse> UpdateAsync(
        Guid learnerId,
        Guid sessionId,
        UpdateStudySessionRequest request,
        CancellationToken ct
    )
    {
        await using var transaction = await transactions.BeginAsync(
            learnerId,
            ct
        );
        var session = await sessions.FindOwnedAsync(learnerId, sessionId, ct)
            ?? throw SelfStudyErrors.Missing();
        var now = clock.GetUtcNow();
        StudySessionChange change;
        try
        {
            change = session.Apply(
                request.ToAction(),
                now,
                Fingerprint(request)
            );
        }
        catch (DomainException error)
        {
            throw FromDomain(error);
        }
        if (!change.Changed)
            return new(StudySessionProjection.Project(session), false, 0);

        var xp = change.Review is { } review
            ? await reviews.RecordAsync(
                learnerId,
                session.Id,
                review.ItemId,
                review.Rating,
                now,
                ct
            )
            : 0;
        if (session.Status == "Completed")
            xp = await rewards.GrantAsync(learnerId, session, now, ct);
        await sessions.SaveAsync(learnerId, session, now, ct);
        await transaction.CommitAsync(ct);
        return new(StudySessionProjection.Project(session), true, xp);
    }

    private static string? Fingerprint(UpdateStudySessionRequest request) =>
        request.RequestKey.HasValue
            ? Convert.ToHexString(
                SHA256.HashData(
                    JsonSerializer.SerializeToUtf8Bytes(
                        request with
                        {
                            RequestKey = null,
                        },
                        FingerprintJson
                    )
                )
            )
            : null;

    private static UseCaseException FromDomain(DomainException error) =>
        new(
            error.Code == "academic.invalid" ? 400 : 409,
            error.Code,
            error.Message
        );
}
