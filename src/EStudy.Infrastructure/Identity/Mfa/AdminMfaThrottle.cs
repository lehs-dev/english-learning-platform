using System.Text.Json;

namespace EStudy.Infrastructure.Identity;

internal sealed class AdminMfaThrottle
{
    private AdminMfaThrottle() { }

    internal AdminMfaThrottle(Guid userId) => UserId = userId;

    public Guid UserId { get; private set; }
    public string Failures { get; private set; } = "[]";

    internal IReadOnlyList<DateTimeOffset> ReadHistory() =>
        JsonSerializer.Deserialize<List<DateTimeOffset>>(Failures) ?? [];

    internal void SetHistory(IReadOnlyList<DateTimeOffset> failures) =>
        Failures = JsonSerializer.Serialize(failures);
}
