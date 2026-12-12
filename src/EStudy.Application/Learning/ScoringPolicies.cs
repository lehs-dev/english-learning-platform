using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public sealed record ScoringPolicyConfig(decimal PassThreshold);
public sealed record ScoringPolicyView(Guid Id, int VersionNumber, string PolicyType, int SchemaVersion,
    ScoringPolicyConfig Config, string Status, Guid Revision, DateTimeOffset CreatedAt,
    DateTimeOffset? ApprovedAt, DateTimeOffset? EffectiveAt, DateTimeOffset? RetiredAt);
public sealed record ScoringPolicyPage(ScoringPolicyView Active, IReadOnlyList<ScoringPolicyView> Items, int Page, bool HasMore);
public sealed record ScoringPolicyCommand(Guid AccountId, Guid? Revision, decimal? Threshold, string Reason,
    Guid? ExpectedActiveId = null, Guid? ExpectedActiveRevision = null);
public sealed record ScoringOverrideCommand(Guid AccountId, Guid Revision, decimal? Threshold);
public interface IScoringPolicies
{
    Task<ScoringPolicyPage> ListAsync(int page, CancellationToken ct);
    Task<ScoringPolicyView> ChangeAsync(string operation, Guid? id, ScoringPolicyCommand command, CancellationToken ct);
}
public static class ScoringPolicyInput
{
    public static ScoringOverrideCommand ParseOverride(JsonElement input)
    {
        Exact(input, "expectedAccountId", "revision", "passThreshold");
        var threshold = input.GetProperty("passThreshold");
        return new(Id(input, "expectedAccountId"), Id(input, "revision"),
            threshold.ValueKind == JsonValueKind.Null ? null : Threshold(threshold));
    }
    public static ScoringPolicyCommand Parse(JsonElement input, string operation)
    {
        switch (operation)
        {
            case "create":
                Exact(input, "expectedAccountId", "policyType", "schemaVersion", "config", "reason");
                break;
            case "edit":
                Exact(input, "expectedAccountId", "revision", "policyType", "schemaVersion", "config", "reason");
                break;
            case "approve":
                Exact(input, "expectedAccountId", "revision", "reason");
                break;
            case "activate":
                Exact(input, "expectedAccountId", "revision", "expectedActiveId", "expectedActiveRevision", "reason");
                break;
            default:
                throw Invalid();
        }
        decimal? threshold = null;
        if (operation is "create" or "edit")
        {
            var type = input.GetProperty("policyType");
            var schema = input.GetProperty("schemaVersion");
            if (type.ValueKind != JsonValueKind.String || type.GetString() != ScoringPolicyVersion.GlobalType ||
                schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out var version) || version != 1)
                throw Invalid();
            var config = input.GetProperty("config");
            Exact(config, "passThreshold");
            threshold = Threshold(config.GetProperty("passThreshold"));
        }
        var reasonValue = input.GetProperty("reason");
        if (reasonValue.ValueKind != JsonValueKind.String || reasonValue.GetString()?.Trim() is not { Length: >= 1 and <= 500 } reason)
            throw Invalid();
        return new(Id(input, "expectedAccountId"), operation == "create" ? null : Id(input, "revision"), threshold, reason,
            operation == "activate" ? Id(input, "expectedActiveId") : null,
            operation == "activate" ? Id(input, "expectedActiveRevision") : null);
    }
    private static void Exact(JsonElement value, params string[] expected)
    {
        if (value.ValueKind != JsonValueKind.Object)
            throw Invalid();
        var names = value.EnumerateObject().Select(p => p.Name).ToArray();
        if (names.Length != expected.Length || !names.ToHashSet(StringComparer.Ordinal).SetEquals(expected))
            throw Invalid();
    }
    private static Guid Id(JsonElement input, string name)
    {
        var value = input.GetProperty(name);
        if (value.ValueKind != JsonValueKind.String || !value.TryGetGuid(out var id) || id == Guid.Empty)
            throw Invalid();
        return id;
    }
    private static decimal Threshold(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out var threshold) || !ScoringPolicyVersion.IsThresholdValid(threshold))
            throw Invalid();
        return threshold;
    }
    private static UseCaseException Invalid() => new(400, "policy.invalid_config", "Only the exact scoring schema v1, valid revisions and 0–100 threshold are allowed.");
}
