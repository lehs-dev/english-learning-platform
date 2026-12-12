using System.Text.Json;

namespace EStudy.Infrastructure.Identity;

internal sealed class AdminMfaThrottle
{
    private AdminMfaThrottle() { }

    internal AdminMfaThrottle(Guid userId) => UserId = userId;

    public Guid UserId { get; private set; }
    public string Failures { get; private set; } = "[]";

    private List<DateTimeOffset> Recent(DateTimeOffset now) =>
        (JsonSerializer.Deserialize<List<DateTimeOffset>>(Failures) ?? [])
            .Where(at => at > now.AddMinutes(-5))
            .ToList();

    internal bool Limited(DateTimeOffset now) => Recent(now).Count >= 5;

    internal void Failed(DateTimeOffset now)
    {
        var recent = Recent(now);
        if (recent.Count < 5)
            recent.Add(now);
        Failures = JsonSerializer.Serialize(recent);
    }
}
