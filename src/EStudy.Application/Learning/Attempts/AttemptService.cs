using System.Security.Cryptography;
using System.Text.Json;
using EStudy.Application.Catalog;
using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.Engagement.Planning;
using EStudy.Domain.Learning.Attempts;

namespace EStudy.Application.Learning.Attempts;

public sealed class AttemptService(
    IPlatformSession session,
    IAttemptStore store,
    IAttemptLessons lessons,
    ICatalogStore catalog,
    IStudyAwards awards,
    IPlanningStore plans,
    TimeProvider clock,
    EStudy.Application.Classroom.IEnrollmentQueries? admissions = null,
    EStudy.Application.Learning.Knowledge.LearningRecord? learning = null
)
{
    public async Task<IReadOnlyList<LessonProgress>> ProgressAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await LockLearnerAsync(learnerId, ct);
        var result = await store.ProgressAsync(learnerId, ct);
        if (admissions != null && result.Any(x => x.Module == "Class"))
        {
            var scoped = result.Where(x => x.Module != "Class").ToList();
            var available = result
                .Where(x => x.Module == "Class")
                .ToDictionary(x => x.LessonId);
            foreach (
                var enrollment in (
                    await admissions.AdmissionsAsync(learnerId, null, ct)
                ).Where(x => x.State == "Active")
            )
            {
                var activity = await admissions.ActivityAsync(
                    learnerId,
                    enrollment.ClassId,
                    ct
                );
                foreach (var group in activity.GroupBy(x => x.LessonId))
                {
                    if (!available.TryGetValue(group.Key, out var row))
                        continue;
                    var last = group.First();
                    var first = group.LastOrDefault(x => x.CompletedAt != null);
                    scoped.Add(
                        row with
                        {
                            EnrollmentId = enrollment.Id,
                            FirstCompletedAt = first?.CompletedAt,
                            LastAttemptId = last.Id,
                            LastActivityAt = last.UpdatedAt,
                        }
                    );
                }
            }
            result = scoped
                .OrderByDescending(x => x.LastActivityAt)
                .ThenBy(x => x.LessonId)
                .ToList();
        }
        await tx.CommitAsync(ct);
        return result;
    }

    public Task<AttemptResponse> StartAsync(
        Guid learnerId,
        StartAttemptCommand command,
        CancellationToken ct
    ) =>
        ReceiptRetry.RunAsync(
            session,
            () => StartOnceAsync(learnerId, command, ct),
            ct
        );

    private async Task<AttemptResponse> StartOnceAsync(
        Guid learnerId,
        StartAttemptCommand command,
        CancellationToken ct
    )
    {
        if (command.RequestId == Guid.Empty || command.LessonId <= 0)
            throw new UseCaseException(
                400,
                "learning.invalid_start",
                "Lesson and request IDs are required."
            );
        await using var transaction = await session.BeginAsync(ct);
        await LockLearnerAsync(learnerId, ct);
        var key = command.RequestId.ToString("D");
        var hash = Hash(command);
        var replay = await ReplayAsync(learnerId, key, hash, ct);
        if (replay is not null)
        {
            await transaction.CommitAsync(ct);
            return replay;
        }

        var lessonId = command.LessonId;
        await LockLessonAsync(
            await lessons.ClassIdAsync(lessonId, ct),
            lessonId,
            ct
        );
        var open = await store.OpenAsync(learnerId, lessonId, ct);
        var utc = clock.GetUtcNow().UtcDateTime;
        var intent = command.RetryOfId.HasValue ? "Practice" : command.Intent;
        if (open is not null)
        {
            var access = await lessons.AccessAsync(
                learnerId,
                lessonId,
                open.VersionId,
                ct
            );
            // Temporary loss of permission must leave the original attempt untouched.
            if (access?.VersionState != "Blocked")
            {
                RequireAccess(access);
                if (command.Restart || command.ExpectedStamp is not null)
                    RequireStamp(open, command.ExpectedStamp);
                if (!command.Restart)
                {
                    var pinned = await MaterialAsync(
                        learnerId,
                        open.VersionId,
                        open.RetryOfId,
                        ct
                    );
                    if (
                        open.Mode
                            != StudyModePolicy.Resolve(
                                pinned,
                                command.Mode,
                                intent
                            )
                        || open.StudyTaskId != command.StudyTaskId
                        || open.Intent != intent
                        || open.Difficulty != command.Difficulty
                        || open.RetryOfId != command.RetryOfId
                    )
                        throw new UseCaseException(
                            409,
                            "learning.session_mode_conflict",
                            "Resume this attempt or restart it."
                        );
                    open.Resume(utc);
                    await session.SaveAsync(ct);
                    var progress = open.Evaluate(
                        pinned,
                        await store.ResultsAsync(open.Id, ct)
                    );
                    var response = Response(open, progress);
                    await RecordAsync(
                        open,
                        key,
                        hash,
                        "Resume",
                        null,
                        null,
                        response,
                        utc,
                        ct
                    );
                    await transaction.CommitAsync(ct);
                    return response;
                }
            }
            open.Abandon(
                access?.VersionState == "Blocked" ? "Blocked" : "Restart",
                utc
            );
            // Release the filtered unique key before adding a replacement.
            await session.SaveAsync(ct);
        }
        else if (command.ExpectedStamp is not null)
            throw Changed();

        var live = RequireAccess(
            await lessons.AccessAsync(learnerId, lessonId, null, ct)
        );
        var material = await MaterialAsync(
            learnerId,
            live.VersionId,
            command.RetryOfId,
            ct
        );
        var attempt = LearningAttempt.Start(
            learnerId,
            material,
            command.RequestId,
            command.Mode,
            intent,
            command.Difficulty,
            utc,
            command.StudyTaskId
        );
        if (
            command.StudyTaskId is long target
            && await plans.PendingTaskAsync(
                learnerId,
                lessonId,
                target,
                null,
                ct
            ) == null
        )
            throw new UseCaseException(
                404,
                "planning.task_missing",
                "No pending task for this lesson."
            );
        store.Add(attempt);
        await session.SaveAsync(ct);
        var started = Response(attempt, attempt.Evaluate(material, []));
        await RecordAsync(
            attempt,
            key,
            hash,
            "Start",
            null,
            null,
            started,
            utc,
            ct
        );
        await transaction.CommitAsync(ct);
        return started;
    }

    public async Task<AttemptView> ReadAsync(
        Guid learnerId,
        long attemptId,
        CancellationToken ct
    )
    {
        await using var transaction = await session.BeginAsync(ct);
        await LockLearnerAsync(learnerId, ct);
        var attempt = await LoadAsync(learnerId, attemptId, ct);
        var material = await MaterialAsync(
            learnerId,
            attempt.VersionId,
            attempt.RetryOfId,
            ct
        );
        var results = await store.ResultsAsync(attempt.Id, ct);
        var byBlock = results.ToDictionary(result => result.BlockId);
        // The original receipt includes any daily award. A later completion retry can award zero.
        var snapshot = Response(attempt, attempt.Evaluate(material, results));
        if (
            attempt.State == "Completed"
            && await store.CompletionReceiptAsync(learnerId, attemptId, ct)
                is string receipt
        )
            snapshot = snapshot with
            {
                XpAwarded = DeserializeReceipt(receipt).XpAwarded,
            };
        var view = new AttemptView(
            snapshot,
            material.Title,
            attempt.Mode,
            attempt.Intent,
            attempt.RetryOfId,
            material
                .Blocks.Where(block =>
                    material.CompletionRule != "CardsOrQuiz"
                    || block.Kind
                        == (
                            attempt.Mode == "Quiz" || attempt.RetryOfId != null
                                ? "Quiz"
                                : "Card"
                        )
                )
                .Select(block =>
                    AttemptBlockView.Project(
                        attempt,
                        block,
                        byBlock.GetValueOrDefault(block.BlockId)
                    )
                )
                .ToArray(),
            attempt.StudyTaskId,
            material.CompletionRule,
            attempt.EndedAt,
            StudyModePolicy.CountsForStudy(material, attempt.Mode)
        );
        await transaction.CommitAsync(ct);
        return view;
    }

    public Task<AttemptResponse> ApplyAsync(
        Guid learnerId,
        AttemptCommand command,
        CancellationToken ct
    ) =>
        ReceiptRetry.RunAsync(
            session,
            () => ApplyOnceAsync(learnerId, command, ct),
            ct
        );

    private async Task<AttemptResponse> ApplyOnceAsync(
        Guid learnerId,
        AttemptCommand command,
        CancellationToken ct
    )
    {
        AttemptAction.RequireKey(command.RequestKey);
        await using var transaction = await session.BeginAsync(ct);
        await LockLearnerAsync(learnerId, ct);
        var hash = Hash(command);
        var replay = await ReplayAsync(learnerId, command.RequestKey, hash, ct);
        if (replay is not null)
        {
            await transaction.CommitAsync(ct);
            return replay;
        }

        var attempt = await LoadAsync(learnerId, command.AttemptId, ct);
        var repeatCompletion =
            attempt.State == "Completed" && command.Kind == "Complete";
        if (!repeatCompletion)
            RequireStamp(attempt, command.ExpectedStamp);
        var material = await MaterialAsync(
            learnerId,
            attempt.VersionId,
            attempt.RetryOfId,
            ct
        );
        var results = (await store.ResultsAsync(attempt.Id, ct)).ToList();
        var utc = clock.GetUtcNow().UtcDateTime;
        var kind = command.Kind;
        if (
            (kind != "Abandon" && command.EndReason is not null)
            || (
                kind is "Pause" or "Resume" or "Complete" or "Abandon"
                && (
                    command.BlockId.HasValue
                    || command.ChoiceNo.HasValue
                    || command.PositionMs.HasValue
                    || command.AnswerText is not null
                )
            )
        )
            throw InvalidAction();
        string? feedback = null,
            solution = null;
        bool? correct = null;
        switch (kind)
        {
            case "Pause":
                attempt.Pause(utc);
                break;
            case "Resume":
                attempt.Resume(utc);
                break;
            case "Abandon":
                attempt.Abandon(command.EndReason, utc);
                break;
            case "Complete":
                if (!repeatCompletion)
                    attempt.Complete(material, results, utc);
                break;
            case "Navigate"
                when command.BlockId is long destination
                    && command.ChoiceNo == null
                    && command.AnswerText == null
                    && command.PositionMs == null:
                attempt.Navigate(material, destination, utc);
                store.Touch(attempt);
                break;
            case "Draft"
            or "Hint"
            or "Reveal"
            or "Answer"
            or "Progress" when command.BlockId is long blockId:
                var previous = results.SingleOrDefault(row =>
                    row.BlockId == blockId
                );
                var result = attempt.Record(
                    material,
                    previous,
                    blockId,
                    kind,
                    command.ChoiceNo,
                    command.AnswerText,
                    command.PositionMs,
                    utc
                );
                store.Touch(attempt);
                if (previous is null)
                {
                    store.Add(result);
                    results.Add(result);
                }
                var block = material.Block(blockId);
                feedback = kind switch
                {
                    "Hint" => block.StudyHint,
                    "Reveal" => block.Solution(attempt.Mode),
                    "Answer" when attempt.Intent != "Test" => block.Explanation,
                    _ => null,
                };
                if (kind == "Answer" && attempt.Intent != "Test")
                {
                    correct = result.IsCorrect;
                    if (correct == false && block.Kind == "Typing")
                        solution = block.Solution(attempt.Mode);
                }
                break;
            default:
                throw InvalidAction();
        }
        var evaluation = attempt.Evaluate(material, results);
        // The database requires a persisted Completed row before any task or award references it.
        await session.SaveAsync(ct);
        var xp =
            kind == "Complete"
            && !repeatCompletion
            && attempt.Intent != "Practice"
            && StudyModePolicy.CountsForStudy(material, attempt.Mode)
                ? await awards.AwardCompletionAsync(
                    attempt,
                    evaluation.IsPerfect,
                    utc,
                    ct
                )
                : 0;
        if (kind == "Complete" && !repeatCompletion && learning != null)
            await learning.CompletedAsync(attempt, material, results, utc, ct);
        var response = Response(attempt, evaluation) with
        {
            XpAwarded = xp,
            Feedback = feedback,
            Solution = solution,
            IsCorrect = correct,
        };
        var answer = kind is "Answer" or "Draft"
            ? JsonSerializer.Serialize(
                new { command.AnswerText, command.ChoiceNo }
            )
            : null;
        await RecordAsync(
            attempt,
            command.RequestKey,
            hash,
            kind,
            command.BlockId,
            answer,
            response,
            utc,
            ct
        );
        await transaction.CommitAsync(ct);
        return response;
    }

    // Apply the same current access checks as for a submission.
    // A retry only grants access to media in the original missed questions.
    public async Task<string> ResolveAttemptMediaAsync(
        Guid actor,
        long attemptId,
        long assetId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await LockLearnerAsync(actor, ct);
        var attempt = await LoadAsync(actor, attemptId, ct);
        if (attempt.RetryOfId.HasValue)
        {
            var subset = await MaterialAsync(
                actor,
                attempt.VersionId,
                attempt.RetryOfId,
                ct
            );
            if (!subset.Blocks.Any(b => b.AssetId == assetId))
                throw Missing();
        }
        if (!await catalog.AccessibleAsync(actor, attemptId, assetId, ct))
            throw Missing();
        var asset = await catalog.AssetAsync(assetId, ct);
        if (asset is not { State: "Ready" })
            throw Missing();
        await tx.CommitAsync(ct);
        return asset.Location;
    }

    private async Task LockLearnerAsync(Guid learnerId, CancellationToken ct)
    {
        await session.LockAsync($"learner:{learnerId:D}", ct);
        await session.RequireAsync(learnerId, "study.learn", ct);
    }

    private async Task LockLessonAsync(
        long? classId,
        long lessonId,
        CancellationToken ct
    )
    {
        if (classId.HasValue)
            await session.LockAsync($"class:{classId.Value}", ct);
        await session.LockAsync($"lesson:{lessonId}", ct);
    }

    private async Task<LearningAttempt> LoadAsync(
        Guid learnerId,
        long id,
        CancellationToken ct
    )
    {
        var attempt = await store.FindAsync(learnerId, id, ct)
            ?? throw Missing();
        await LockLessonAsync(attempt.ClassId, attempt.LessonId, ct);
        if (
            attempt.ClassId != null
            && admissions != null
            && await admissions.AttemptEnrollmentAsync(learnerId, id, ct)
                == null
        )
            throw Missing();
        RequireAccess(
            await lessons.AccessAsync(
                learnerId,
                attempt.LessonId,
                attempt.VersionId,
                ct
            )
        );
        return attempt;
    }

    private async Task<AttemptMaterial> MaterialAsync(
        Guid learnerId,
        long versionId,
        long? retryOfId,
        CancellationToken ct
    )
    {
        var material = await lessons.MaterialAsync(versionId, ct);
        if (retryOfId is not long originalId)
            return material;
        var original = await store.FindAsync(learnerId, originalId, ct)
            ?? throw Missing();
        return material.ForRetry(
            original,
            await store.ResultsAsync(original.Id, ct)
        );
    }

    private async Task<AttemptResponse?> ReplayAsync(
        Guid learnerId,
        string key,
        byte[] hash,
        CancellationToken ct
    )
    {
        var recorded = await store.ReceiptAsync(learnerId, key, ct);
        if (recorded is null)
            return null;
        await LoadAsync(learnerId, recorded.AttemptId, ct);
        if (!recorded.PayloadHash.AsSpan().SequenceEqual(hash))
            throw new UseCaseException(
                409,
                "learning.conflicting_request",
                "This request key was already used for a different command."
            );
        return DeserializeReceipt(recorded.ResponseJson);
    }

    private static AttemptResponse DeserializeReceipt(string json) =>
        JsonSerializer.Deserialize<AttemptResponse>(json)
        ?? throw new InvalidOperationException("Unreadable attempt receipt.");

    private async Task RecordAsync(
        LearningAttempt attempt,
        string key,
        byte[] hash,
        string kind,
        long? blockId,
        string? answer,
        AttemptResponse response,
        DateTime utc,
        CancellationToken ct
    )
    {
        store.Add(
            AttemptAction.Record(
                attempt,
                key,
                hash,
                kind,
                blockId,
                answer,
                JsonSerializer.Serialize(response),
                utc
            )
        );
        await session.SaveAsync(ct);
    }

    private static byte[] Hash<T>(T command) =>
        SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(command));

    private static AttemptResponse Response(
        LearningAttempt attempt,
        AttemptEvaluation evaluation
    ) =>
        new(
            attempt.Id,
            attempt.LessonId,
            attempt.VersionId,
            attempt.State,
            attempt.Stamp,
            attempt.CursorNo,
            evaluation.CanComplete,
            attempt.ScorePct,
            0,
            null,
            null
        );

    private static AttemptAccess RequireAccess(AttemptAccess? access) =>
        access is { CanStudy: true } ? access : throw Missing();

    private static void RequireStamp(LearningAttempt attempt, byte[]? stamp)
    {
        if (stamp is null || !stamp.AsSpan().SequenceEqual(attempt.Stamp))
            throw Changed();
    }

    private static UseCaseException Missing() =>
        new(404, "content.not_found", "Lesson or attempt unavailable.");

    private static UseCaseException Changed() =>
        new(
            409,
            "learning.session_concurrent_update",
            "Refresh the attempt and retry."
        );

    private static UseCaseException InvalidAction() =>
        new(400, "learning.invalid_action", "Invalid attempt action.");
}
