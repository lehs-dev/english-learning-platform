using EStudy.Application.Catalog;
using EStudy.Application.Learning.Attempts;
using Microsoft.Extensions.DependencyInjection;
using static PlatformAssert;

internal static class StudyModeChecks
{
    internal static async Task RunAsync(
        IServiceProvider app,
        PlatformUsers users,
        CancellationToken ct
    )
    {
        var learner = users.Learner;
        var admin = users.Admin;
        var lessons = app.GetRequiredService<LessonService>();
        var attempts = app.GetRequiredService<AttemptService>();
        var catalog = app.GetRequiredService<CatalogService>();
        async Task<long> Publish(string module, BlockDraft block)
        {
            var lesson = await lessons.CreateAsync(
                admin,
                module,
                null,
                null,
                null,
                ct
            );
            var draft = await lessons.DraftAsync(
                admin,
                lesson.Id,
                new(module, 1, 5, "AllRequired", [block]),
                ct
            );
            await lessons.PublishAsync(
                admin,
                lesson.Id,
                draft.Id,
                draft.Stamp,
                ct
            );
            return lesson.Id;
        }

        async Task<AttemptResponse> Submit(
            AttemptResponse start,
            string? answer
        )
        {
            var view = await attempts.ReadAsync(learner, start.AttemptId, ct);
            var progress = await attempts.ApplyAsync(
                learner,
                new(
                    start.AttemptId,
                    Guid.NewGuid().ToString(),
                    answer == null ? "Progress" : "Answer",
                    start.Stamp,
                    view.Blocks.Single().BlockId,
                    AnswerText: answer
                ),
                ct
            );
            return await attempts.ApplyAsync(
                learner,
                new(
                    start.AttemptId,
                    Guid.NewGuid().ToString(),
                    "Complete",
                    progress.Stamp
                ),
                ct
            );
        }

        var passage = await Publish(
            "Passage",
            new(
                "Translation",
                "Hello",
                "Xin chào",
                Unit: "Word",
                AcceptedAnswers: ["Hi"]
            )
        );
        var read = await attempts.StartAsync(
            learner,
            new(passage, Guid.NewGuid(), "Read"),
            ct
        );
        var view = await attempts.ReadAsync(learner, read.AttemptId, ct);
        var finished = await Submit(read, null);
        Check(
            !view.CountsForStudy
                && view.Blocks.Single()
                    is { TextEn: "Hello", TextVi: "Xin chào" }
                && finished
                    is { State: "Completed", ScorePct: null, XpAwarded: 0 }
                && (await attempts.ProgressAsync(learner, ct))
                    .Single(p => p.LessonId == passage)
                    .FirstCompletedAt == null,
            "read without typing cannot replace a required translation or earn XP"
        );
        var forward = await attempts.StartAsync(
            learner,
            new(passage, Guid.NewGuid(), "EnVi"),
            ct
        );
        await Denied(
            () =>
                attempts.StartAsync(
                    learner,
                    new(passage, Guid.NewGuid(), "ViEn"),
                    ct
                ),
            "learning.session_mode_conflict"
        );
        var wrong = await Submit(forward, "Hi");
        Check(
            wrong is { ScorePct: 0, XpAwarded: 20 },
            "English alternative does not satisfy the Vietnamese target"
        );
        var retry = await attempts.StartAsync(
            learner,
            new(passage, Guid.NewGuid(), RetryOfId: forward.AttemptId),
            ct
        );
        Check(
            (await attempts.ReadAsync(learner, retry.AttemptId, ct)).Mode
                == "EnVi"
                && (await Submit(retry, "Xin chào"))
                    is { ScorePct: 100, XpAwarded: 0 },
            "retry preserves translation direction and cannot award Perfect"
        );
        var reverse = await attempts.StartAsync(
            learner,
            new(passage, Guid.NewGuid()),
            ct
        );
        Check(
            (
                await attempts.ReadAsync(learner, reverse.AttemptId, ct)
            ).Blocks.Single()
                is { TextEn: null, TextVi: "Xin chào" }
                && (await Submit(reverse, "Hi"))
                    is { ScorePct: 100, XpAwarded: 10 },
            "default reverse translation accepts an English alternative and awards only first Perfect"
        );

        var recording = await catalog.RegisterAssetAsync(
            admin,
            "Audio",
            "private/dictation.wav",
            null,
            null,
            1500,
            ct
        );
        await catalog.ApproveAssetAsync(admin, recording.Id, ct);
        var typing = await Publish(
            "Typing",
            new(
                "Typing",
                "Hello",
                "Xin chào",
                Unit: "Word",
                AssetId: recording.Id
            )
        );
        var dictation = await attempts.StartAsync(
            learner,
            new(typing, Guid.NewGuid(), "Dictation"),
            ct
        );
        Check(
            await attempts.ResolveAttemptMediaAsync(
                learner,
                dictation.AttemptId,
                recording.Id,
                ct
            ) == recording.Location
                && (await Submit(dictation, "Hello"))
                    is { ScorePct: 100, XpAwarded: 30 },
            "a ready audio prompt supports graded dictation"
        );
    }
}
