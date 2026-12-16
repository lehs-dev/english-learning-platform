namespace EStudy.Core.Tests.Shared;

internal sealed class TestClock(DateTimeOffset value) : TimeProvider
{
    internal DateTimeOffset Value { get; set; } = value;

    public override DateTimeOffset GetUtcNow() => Value;
}
