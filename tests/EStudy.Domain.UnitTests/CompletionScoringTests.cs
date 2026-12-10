using EStudy.Domain.Common;
using EStudy.Domain.Learning;

namespace EStudy.Domain.UnitTests;

public sealed class CompletionScoringTests
{
    private static readonly Guid First = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Second = new("00000000-0000-0000-0000-000000000002");

    [Fact]
    public void MissingRequiredFinalAttemptRejectsCompletionEvenWithZeroPoints()
    {
        var error = Assert.Throws<DomainException>(() => CompletionScoring.Calculate(
            [new(First, true, 0m)], [new(First, 1, false, null)], 80m));
        Assert.Equal("learning.required_activity_incomplete", error.Code);
    }

    [Fact]
    public void IncorrectAcceptedAnswerAllowsCompletionButDoesNotPass()
    {
        var score = CompletionScoring.Calculate([new(First, true, 5m)], [new(First, 1, true, 0m)], 80m);
        Assert.Equal(0m, score.EarnedPoints);
        Assert.Equal(5m, score.MaxPoints);
        Assert.Equal<decimal?>(0m, score.ScorePercent);
        Assert.Equal<bool?>(false, score.Passed);
    }

    [Fact]
    public void LatestAcceptedFinalByAttemptNumberWinsNotBestOrInputOrder()
    {
        var score = CompletionScoring.Calculate([new(First, true, 10m)],
            [new(First, 3, false, null), new(First, 2, true, 2m), new(First, 1, true, 10m)], 80m);
        Assert.Equal(2m, score.EarnedPoints);
        Assert.Equal<bool?>(false, score.Passed);
    }

    [Fact]
    public void OptionalExerciseIsNeitherRequiredNorScored()
    {
        CompletionExercise[] exercises = [new(First, true, 5m), new(Second, false, 100m)];
        var withoutOptional = CompletionScoring.Calculate(exercises, [new(First, 1, true, 4m)], 80m);
        var withOptional = CompletionScoring.Calculate(exercises,
            [new(First, 1, true, 4m), new(Second, 1, true, 100m)], 80m);
        Assert.Equal(5m, withOptional.MaxPoints);
        Assert.Equal(4m, withOptional.EarnedPoints);
        Assert.Equal(withoutOptional.ScorePercent, withOptional.ScorePercent);
        Assert.Equal<bool?>(true, withOptional.Passed);
    }

    [Fact]
    public void WeightedPointsUseSumNotAverageOfExercisePercentages()
    {
        var score = CompletionScoring.Calculate([new(First, true, 1m), new(Second, true, 9m)],
            [new(First, 1, true, 0m), new(Second, 1, true, 9m)], 80m);
        Assert.Equal<decimal?>(90m, score.ScorePercent);
        Assert.Equal<bool?>(true, score.Passed);
    }

    [Fact]
    public void RoundedDisplayAtThresholdDoesNotTurnFailureIntoPass()
    {
        var below = CompletionScoring.Calculate([new(First, true, 100m)], [new(First, 1, true, 79.9999999m)], 80m);
        var exact = CompletionScoring.Calculate([new(First, true, 100m)], [new(First, 1, true, 80m)], 80m);
        Assert.Equal<decimal?>(80m, below.ScorePercent);
        Assert.Equal<bool?>(false, below.Passed);
        Assert.Equal<decimal?>(80m, exact.ScorePercent);
        Assert.Equal<bool?>(true, exact.Passed);
    }

    [Fact]
    public void EmptyAndUnscoredRequiredSnapshotsHaveNullPassAndPercent()
    {
        var empty = CompletionScoring.Calculate([], [], 80m);
        var zero = CompletionScoring.Calculate([new(First, true, 0m)], [new(First, 1, true, 0m)], 80m);
        foreach (var score in new[] { empty, zero })
        {
            Assert.Equal(0m, score.EarnedPoints);
            Assert.Equal(0m, score.MaxPoints);
            Assert.Null(score.ScorePercent);
            Assert.Null(score.Passed);
        }
    }

    [Fact]
    public void UsesProvidedPinnedThresholdRatherThanGlobalDefault()
    {
        var result = CompletionScoring.Calculate([new(First, true, 100m)], [new(First, 1, true, 75m)], 70m);
        Assert.Equal<bool?>(true, result.Passed);
    }

    [Fact]
    public void ForeignExerciseAttemptCannotSatisfyRequiredActivity()
    {
        var error = Assert.Throws<DomainException>(() => CompletionScoring.Calculate(
            [new(First, true, 10m)], [new(Second, 1, true, 10m)], 80m));
        Assert.Equal("learning.invalid_completion_snapshot", error.Code);
    }

    [Fact]
    public void DuplicateAttemptNumberAndDuplicateExerciseAreRejected()
    {
        Assert.Throws<DomainException>(() => CompletionScoring.Calculate(
            [new(First, true, 10m)], [new(First, 1, true, 10m), new(First, 1, true, 0m)], 80m));
        Assert.Throws<DomainException>(() => CompletionScoring.Calculate(
            [new(First, true, 10m), new(First, true, 10m)], [], 80m));
    }

    [Fact]
    public void AcceptedFinalMustHavePointsWithinSnapshotCap()
    {
        foreach (var points in new decimal?[] { null, -1m, 11m })
            Assert.Throws<DomainException>(() => CompletionScoring.Calculate(
                [new(First, true, 10m)], [new(First, 1, true, points)], 80m));
    }

    [Fact]
    public void InvalidThresholdAndNegativeMaxAreRejected()
    {
        Assert.Throws<DomainException>(() => CompletionScoring.Calculate([], [], -1m));
        Assert.Throws<DomainException>(() => CompletionScoring.Calculate([], [], 101m));
        Assert.Throws<DomainException>(() => CompletionScoring.Calculate([new(First, true, -1m)], [], 80m));
    }
}
