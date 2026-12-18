using EStudy.Core.Tests.Shared;
using EStudy.Domain.Common;
using EStudy.Domain.Learning.Attempts;
using EStudy.Domain.Learning.Knowledge;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests;

internal static class StudyModeTests
{
    private static readonly DateTime Now = DateTime.UtcNow;
    private static readonly Guid Learner = Guid.NewGuid();
    private static readonly AttemptBlock Translation = new(
        1,
        1,
        1,
        "Translation",
        true,
        "Hello",
        "Xin chào",
        Accepted: ["Hi"]
    );
    private static readonly AttemptBlock Quiz = new(
        2,
        1,
        2,
        "Quiz",
        true,
        "Question",
        Options: [new(1, "Yes", true), new(2, "No", false)]
    );
    private static readonly AttemptBlock Typing = new(
        1,
        1,
        1,
        "Typing",
        true,
        "Hello",
        "Xin chào",
        AssetId: 1,
        AssetKind: "Audio"
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Study modes",
            (
                "Knowledge evidence distinguishes a rule from an unrelated typo",
                () => Sync(Knowledge)
            ),
            ("All module/mode pairs, defaults and practice", () =>
                Sync(Matrix)
            ),
            ("Read is ungraded and cannot replace required translation", () =>
                Sync(Reading)
            ),
            ("Audio and quiz requirements reject invalid material", () =>
                Sync(MaterialChecks)
            ),
            ("Translation alternatives are scoped to the target language", () =>
                Sync(Direction)
            )
        );

    private static AttemptMaterial Lesson(
        string module,
        params AttemptBlock[] blocks
    ) =>
        new(
            1,
            1,
            module,
            module == "Class" ? 1 : null,
            "Live",
            module == "Class" ? "Manual" : "AllRequired",
            "Lesson",
            blocks
        );

    private static LearningAttempt Start(
        AttemptMaterial lesson,
        string mode,
        string intent = "Study"
    ) =>
        LearningAttempt.Start(
            Learner,
            lesson,
            Guid.NewGuid(),
            mode,
            intent,
            null,
            Now
        );

    private static void Reject(
        Action action,
        string code = "learning.invalid_mode"
    )
    {
        try
        {
            action();
        }
        catch (DomainException e) when (e.Code == code)
        {
            return;
        }
        throw new InvalidOperationException($"Expected {code}");
    }

    private static void Matrix()
    {
        (AttemptMaterial Lesson, string[] Modes)[] matrix =
        [
            (Lesson("Typing", Typing), ["Typing", "Dictation", "Shadowing"]),
            (
                Lesson(
                    "Vocab",
                    new AttemptBlock(1, 1, 1, "Card", true, SenseId: 1),
                    Quiz
                ),
                ["Flashcards", "Deep", "Quiz"]
            ),
            (Lesson("Grammar", Quiz), ["Standard", "Quiz"]),
            (
                Lesson(
                    "Pronounce",
                    new AttemptBlock(1, 1, 1, "Audio", true, AssetId: 1)
                ),
                ["ListenSpeak", "Shadowing"]
            ),
            (Lesson("Sentence", Translation), ["ViEn", "EnVi"]),
            (Lesson("Passage", Translation), ["ViEn", "EnVi", "Read"]),
            (Lesson("News", Translation), ["ViEn", "EnVi", "Read"]),
            (
                Lesson(
                    "Video",
                    new AttemptBlock(1, 1, 1, "Video", true, AssetId: 1),
                    Quiz
                ),
                ["Standard", "Quiz"]
            ),
            (Lesson("Class", Quiz), ["Standard"]),
        ];
        var modes = matrix
            .SelectMany(row => row.Modes)
            .Append("Other")
            .Distinct();
        foreach (var (lesson, supported) in matrix)
        {
            foreach (var mode in modes)
            {
                if (mode == "Standard" || supported.Contains(mode))
                {
                    var expected = mode == "Standard" ? supported[0] : mode;
                    Equal(expected, Start(lesson, mode).Mode);
                    Equal(expected, Start(lesson, mode, "Practice").Mode);
                }
                else
                    Reject(() => Start(lesson, mode));
            }
            Reject(() => Start(lesson, "Standard", "Other"));
        }
    }

    private static void Reading()
    {
        var lesson = Lesson("News", Translation);
        var read = Start(lesson, "Read");
        Reject(() => Start(lesson, "Read", "Test"));
        Reject(
            () =>
                read.Record(
                    lesson,
                    null,
                    1,
                    "Answer",
                    null,
                    "Xin chào",
                    null,
                    Now
                ),
            "learning.invalid_progress"
        );
        var result = read.Record(
            lesson,
            null,
            1,
            "Progress",
            null,
            null,
            null,
            Now
        );
        read.Complete(lesson, [result], Now);
        Equal<decimal?>(null, read.ScorePct);
        Equal(false, StudyModePolicy.CountsForStudy(lesson, "Read"));
        var plain = Lesson(
            "Passage",
            new AttemptBlock(1, 1, 1, "Text", true, "Plain")
        );
        Equal("Read", Start(plain, "Standard").Mode);
        Equal(true, StudyModePolicy.CountsForStudy(plain, "Read"));
    }

    private static void MaterialChecks()
    {
        Reject(
            () =>
                Start(
                    Lesson("Typing", Typing with { AssetId = null }),
                    "Dictation"
                ),
            "learning.audio_required"
        );
        Reject(
            () =>
                Start(
                    Lesson("Typing", Typing with { AssetKind = "Image" }),
                    "Dictation"
                ),
            "learning.audio_required"
        );
        Reject(() =>
            Start(
                Lesson(
                    "Grammar",
                    new AttemptBlock(1, 1, 1, "Text", true, "Plain")
                ),
                "Quiz"
            )
        );
        Reject(
            () => Start(Lesson("Grammar", Quiz with { Options = [] }), "Quiz"),
            "learning.invalid_quiz"
        );
        Reject(
            () =>
                Start(
                    Lesson(
                        "Grammar",
                        Quiz with
                        {
                            Options = [new(1, "Yes", true), new(2, "No", true)],
                        }
                    ),
                    "Quiz"
                ),
            "learning.invalid_quiz"
        );
        Reject(
            () => Start(Lesson("Grammar", Quiz with { TextEn = " " }), "Quiz"),
            "learning.invalid_quiz"
        );
        Reject(() => Start(Lesson("Sentence", Quiz), "ViEn"));
    }

    private static void Knowledge()
    {
        var b = Typing with { TextEn = "She goes to work by bus." };
        var lesson = Lesson("Typing", b);
        string Outcome(
            string answer,
            string intent = "Study",
            string mode = "Typing"
        )
        {
            var a = Start(lesson, mode, intent);
            var r = a.Record(
                lesson,
                null,
                1,
                "Answer",
                null,
                answer,
                null,
                Now
            );
            return EvidenceRule.Outcome(
                "Target",
                "She go to work by bus.",
                a,
                b,
                r
            );
        }
        Equal("Miss", Outcome("She go to work by bus."));
        Equal("Seen", Outcome("She goes to work by buus."));
        Equal("Practice", Outcome(b.TextEn!, "Practice"));
        Equal("Correct", Outcome(b.TextEn!, "Test"));
        Equal("Listening", EvidenceRule.Skill("Dictation", "Typing"));
        Equal("Writing", EvidenceRule.Skill("ViEn", "Translation"));
        Equal("Recognition", EvidenceRule.Skill("Quiz", "Quiz"));
        var date = new DateOnly(2026, 12, 18);
        KnowledgeFact first = new("Correct", date, 1);
        KnowledgeFact second = new("Correct", date.AddDays(1), 2);
        Equal(
            "Consolidate",
            KnowledgeProgress.From([first, first, first]).Stage
        );
        Equal(
            "Consolidate",
            KnowledgeProgress
                .From([first, first, second with { LessonId = 1 }])
                .Stage
        );
        var learned = KnowledgeProgress.From([first, first, second]);
        Equal("Mastered", learned.Stage);
        Equal(date.AddDays(8), learned.NextReview);
        var lapse = KnowledgeProgress.From([
            first,
            first,
            second,
            new("Miss", date.AddDays(2), 1),
        ]);
        Equal("Learning", lapse.Stage);
        Equal(3, lapse.Correct);
        Equal(date.AddDays(3), lapse.NextReview);
    }

    private static void Direction()
    {
        var lesson = Lesson("Sentence", Translation);
        bool? Grade(string mode, string answer) =>
            Start(lesson, mode)
                .Record(lesson, null, 1, "Answer", null, answer, null, Now)
                .IsCorrect;
        Equal<bool?>(true, Grade("EnVi", "Xin chào"));
        Equal<bool?>(false, Grade("EnVi", "Hello"));
        Equal<bool?>(false, Grade("EnVi", "Hi"));
        Equal<bool?>(true, Grade("ViEn", "Hi"));
        Equal<bool?>(true, Grade("ViEn", "Hello"));
        Equal<bool?>(false, Grade("ViEn", "Xin chào"));
    }
}
