using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

public sealed class TeacherApplicationUseCases(
    ITeacherApplicationStore store,
    IIdentityAccess identity,
    TimeProvider clock
)
{
    private const int PageSize = 20;

    private async Task RequireLearnerAsync(Actor actor, CancellationToken ct)
    {
        if (
            actor.Has(Permissions.AdminAccess)
            || !await store.IsActiveLearnerAsync(actor.Id, ct)
        )
            throw new UseCaseException(
                403,
                "teacher_application.not_eligible",
                "Only active Learners may apply."
            );
    }

    public async Task<TeacherApplicationView> GetAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        await RequireLearnerAsync(actor, ct);
        var latest = await store.LatestAsync(actor.Id, ct);
        return new(actor.Id, latest is null ? null : ToDto(latest));
    }

    public async Task<TeacherApplicationView> SubmitAsync(
        Actor actor,
        TeacherApplicationInput input,
        CancellationToken ct
    )
    {
        await RequireLearnerAsync(actor, ct);
        if (input.ExpectedAccountId != actor.Id)
            throw new UseCaseException(
                409,
                "teacher_application.account_changed",
                "Account changed. Reload before submitting."
            );
        if (
            input.RequestId == Guid.Empty
            || input.PreviousApplicationId == Guid.Empty
            || input.PreviousRevision == Guid.Empty
            || (input.PreviousApplicationId is null)
                != (input.PreviousRevision is null)
        )
            throw new UseCaseException(
                400,
                "teacher_application.invalid_request",
                "A request ID and matching previous revision are required."
            );
        TeacherApplicationForm form;
        try
        {
            form = new(
                input.FullName,
                input.Bio,
                input.TeachingExperience,
                input.Motivation,
                input.QualificationSummary
            );
        }
        catch (DomainException ex)
        {
            throw new UseCaseException(400, ex.Code, ex.Message);
        }

        return await store.InLearnerTransactionAsync(
            actor.Id,
            async token =>
            {
                var currentActor = await identity.GetActorAsync(actor.Id, token)
                    ?? throw new UseCaseException(
                        401,
                        "identity.invalid_session",
                        "Sign in again."
                    );
                await RequireLearnerAsync(currentActor, token);
                var replay = await store.FindOwnedAsync(
                    actor.Id,
                    input.RequestId,
                    token
                );
                if (replay is not null)
                {
                    var predecessor = input.PreviousApplicationId
                        is Guid previousId
                        ? await store.FindOwnedAsync(
                            actor.Id,
                            previousId,
                            token
                        )
                        : null;
                    if (
                        replay.PreviousApplicationId
                            != input.PreviousApplicationId
                        || (
                            input.PreviousApplicationId is not null
                            && predecessor?.Rev != input.PreviousRevision
                        )
                        || !SameForm(replay.Form, form)
                    )
                        throw new UseCaseException(
                            409,
                            "teacher_application.request_conflict",
                            "Request ID has already been used."
                        );
                    return new TeacherApplicationView(actor.Id, ToDto(replay));
                }

                var latest = await store.LatestAsync(actor.Id, token);
                if (
                    latest?.Id != input.PreviousApplicationId
                    || latest?.Rev != input.PreviousRevision
                    || (
                        latest is not null
                        && latest.Status != TeacherApplicationStatus.Rejected
                    )
                )
                    throw new UseCaseException(
                        409,
                        "teacher_application.state_changed",
                        "Reload the current application before submitting."
                    );

                TeacherApplication application;
                try
                {
                    application = latest is null
                        ? TeacherApplication.Submit(
                            input.RequestId,
                            actor.Id,
                            form,
                            Guid.NewGuid(),
                            clock.GetUtcNow()
                        )
                        : latest.Reapply(
                            actor.Id,
                            input.RequestId,
                            form,
                            Guid.NewGuid(),
                            clock.GetUtcNow()
                        );
                }
                catch (DomainException ex)
                {
                    throw new UseCaseException(409, ex.Code, ex.Message);
                }
                store.Add(application);
                return new TeacherApplicationView(actor.Id, ToDto(application));
            },
            ct
        );
    }

    public Task<TeacherApplicationQueuePage> QueueAsync(
        Actor actor,
        int page,
        CancellationToken ct
    )
    {
        RequireReview(actor);
        if (page < 1 || page > int.MaxValue / PageSize)
            throw new UseCaseException(
                400,
                "teacher_application.invalid_page",
                "Invalid page."
            );
        return store.QueueAsync(actor.Id, page, PageSize, ct);
    }

    public async Task<TeacherApplicationDetail> DetailAsync(
        Actor actor,
        Guid id,
        CancellationToken ct
    )
    {
        RequireReview(actor);
        var application = await store.PendingForReviewAsync(actor.Id, id, ct)
            ?? throw new UseCaseException(
                404,
                "teacher_application.not_found",
                "Application not found."
            );
        return new(actor.Id, ToDto(application));
    }

    private static void RequireReview(Actor actor)
    {
        if (
            !actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.TeacherApplicationReview)
        )
            throw new UseCaseException(
                403,
                "teacher_application.forbidden",
                "Teacher application review permission required."
            );
    }

    private static bool SameForm(
        TeacherApplicationForm a,
        TeacherApplicationForm b
    ) =>
        a.FullName == b.FullName
        && a.Bio == b.Bio
        && a.TeachingExperience == b.TeachingExperience
        && a.Motivation == b.Motivation
        && a.QualificationSummary == b.QualificationSummary;

    private static TeacherApplicationDto ToDto(TeacherApplication a) =>
        new(
            a.Id,
            a.Rev,
            a.PreviousApplicationId,
            a.Status.ToString(),
            a.SubmittedAt,
            a.DecidedAt,
            a.DecisionReason,
            a.Form.FullName,
            a.Form.Bio,
            a.Form.TeachingExperience,
            a.Form.Motivation,
            a.Form.QualificationSummary
        );
}
