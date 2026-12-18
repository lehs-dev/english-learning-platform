using System.Security.Cryptography;
using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Learning.Attempts;
using EStudy.Domain.Engagement.Planning;
using Microsoft.AspNetCore.DataProtection;
using static V2Call;
using static V2PlanningEndpoints;

internal static class V2AttemptEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "claimStudyDevice", c => Claim(c, false));
        V2Call.Map(api, "transferStudyDevice", c => Claim(c, true));
        V2Call.Map(api, "releaseStudyDevice", async c =>
        {
            await c.Command.ReleaseAsync(Guid.Parse(c.Text("leaseId")), c.Ct);
            c.Status = 204;
            return null;
        });
        V2Call.Map(
            api,
            "startAttempt",
            async c =>
            {
                var result = await c.Get<AttemptService>()
                    .StartAsync(
                        c.Actor,
                        new(
                            Parse(c.Text("lessonId")),
                            c.Key,
                            c.Optional("mode") ?? "Standard",
                            c.Optional("intent") ?? "Study",
                            (byte?)c.Int("difficulty"),
                            c.Ref("retryOfId"),
                            c.Flag("restart") ?? false,
                            c.Optional("expectedStamp") == null
                                ? null
                                : c.Stamp,
                            c.Ref("studyTaskId")
                        ),
                        c.Ct
                    );
                if (
                    (
                        await c.Get<IAttemptStore>()
                            .FindAsync(c.Actor, result.AttemptId, c.Ct)
                    )?.RequestId == c.Key
                )
                    c.Status = 201;
                return Receipt(result, [], null, null);
            },
            CheckReplay
        );
        V2Call.Map(api, "getAttempt", async c =>
        {
            var v = await c.Get<AttemptService>()
                .ReadAsync(c.Actor, c.Id("attemptId"), c.Ct);
            return new
            {
                attempt = Receipt(v.Attempt, [], null, null),
                v.Title,
                v.Mode,
                v.Intent,
                retryOfId = Str(v.RetryOfId),
                enrollmentId = Str(
                    await c.Get<EStudy.Application.Classroom.IEnrollmentQueries>()
                        .AttemptEnrollmentAsync(
                            c.Actor,
                            v.Attempt.AttemptId,
                            c.Ct
                        )
                ),
                studyTaskId = Str(v.StudyTaskId),
                completionRule = v.CompletionRule == "SelfPaced"
                    ? "Manual"
                    : v.CompletionRule,
                countsForStudy = v.CountsForStudy && v.Intent != "Practice",
                endedAt = Utc(v.EndedAt),
                blocks = v.Blocks.Select(b => new
                {
                    blockId = Str(b.BlockId),
                    b.SortNo,
                    b.Kind,
                    b.Required,
                    textEn = b.Kind == "Document" ? null : b.TextEn,
                    b.TextVi,
                    markdown = b.Kind == "Document" ? b.TextEn : null,
                    assetId = Str(b.AssetId),
                    senseId = Str(b.SenseId),
                    soundId = Str(b.SoundId),
                    b.StartMs,
                    b.EndMs,
                    b.Choices,
                    b.AnswerText,
                    b.ChoiceNo,
                    b.PositionMs,
                    b.TryCount,
                    b.Done,
                    b.IsCorrect,
                    b.Hint,
                    b.Solution,
                    b.Explanation,
                }),
            };
        });
        V2Call.Map(
            api,
            "actOnAttempt",
            async c =>
            {
                var kind = c.Text("kind");
                var date = c.Command.Today;
                var before =
                    kind == "Complete"
                        ? (await History(c, date)).Select(x => x.Id).ToHashSet()
                        : [];
                var result = await c.Get<AttemptService>()
                    .ApplyAsync(
                        c.Actor,
                        new(
                            c.Id("attemptId"),
                            c.Key.ToString("D"),
                            kind,
                            c.Stamp,
                            c.Ref("blockId"),
                            (short?)c.Int("choiceNo"),
                            c.Optional("answerText"),
                            c.Int("positionMs"),
                            c.Optional("endReason")
                        ),
                        c.Ct
                    );
                var grants =
                    kind == "Complete"
                        ? (await History(c, date))
                            .Where(x => !before.Contains(x.Id))
                            .ToArray()
                        : [];
                long? task =
                    kind == "Complete"
                        ? (await Tasks(c, null))
                            .SingleOrDefault(t =>
                                t.CompletedAttemptId == result.AttemptId
                            )
                            ?.StudyTaskId
                        : null;
                return Receipt(result, grants, task, kind);
            },
            CheckReplay
        );
        V2Call.Map(api, "listLessonProgress", async c =>
        {
            var rows = await c.Get<AttemptService>()
                .ProgressAsync(c.Actor, c.Ct);
            return c.Page(
                rows.Where(r =>
                        (
                            c.Query("lessonId") == null
                            || Str(r.LessonId) == c.Query("lessonId")
                        )
                        && (
                            c.Query("module") == null
                            || c.Query("module") == r.Module
                        )
                    )
                    .Select(r => new
                    {
                        lessonId = Str(r.LessonId),
                        enrollmentId = Str(r.EnrollmentId),
                        firstCompletedAt = Utc(r.FirstCompletedAt),
                        lastAttemptId = Str(r.LastAttemptId),
                        lastActivityAt = Utc(r.LastActivityAt),
                        r.BestScore,
                    })
            );
        });
    }

    private static async Task CheckReplay(V2Call c, CommandReceipt receipt)
    {
        using var doc = JsonDocument.Parse(receipt.Body);
        await c.Get<AttemptService>()
            .ReadAsync(
                c.Actor,
                Parse(doc.RootElement.GetProperty("attemptId").GetString()!),
                c.Ct
            );
    }

    private static async Task<object?> Claim(V2Call c, bool transfer)
    {
        var protector = c.Protector("Transfer" + c.Command.Browser);
        Guid? token = null;
        if (transfer)
        {
            try
            {
                token = Guid.Parse(
                    protector.Unprotect(c.Text("transferToken"))
                );
            }
            catch (CryptographicException)
            {
                throw new UseCaseException(
                    409,
                    "learning.transfer_expired",
                    "Request transfer again."
                );
            }
        }
        var lease = await c.Command.ClaimAsync(
            token,
            id => protector.Protect(id.ToString("D")),
            c.Ct
        );
        return new { lease.LeaseId, lease.ExpiresAt };
    }

    private static object Receipt(
        AttemptResponse r,
        IEnumerable<XpAward> grants,
        long? task,
        string? kind
    ) =>
        new
        {
            attemptId = Str(r.AttemptId),
            lessonId = Str(r.LessonId),
            versionId = Str(r.VersionId),
            r.State,
            r.Stamp,
            r.CursorNo,
            canComplete = r.State == "Active" && r.CanComplete,
            r.ScorePct,
            r.XpAwarded,
            feedback = kind == "Reveal" ? null : r.Feedback,
            solution = kind == "Reveal" ? r.Feedback : r.Solution,
            r.IsCorrect,
            completedTaskId = Str(task),
            grants = grants.Select(Entry),
        };
}
