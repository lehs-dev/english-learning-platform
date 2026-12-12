namespace EStudy.Domain.Learning;

public sealed record SubmitAnswerOutcome(
    AnswerSubmission? Submission,
    bool Replayed,
    bool IdlePaused
);
