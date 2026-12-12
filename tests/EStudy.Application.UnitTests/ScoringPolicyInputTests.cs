using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Learning;
using Xunit;

namespace EStudy.Application.UnitTests;

public sealed class ScoringPolicyInputTests
{
    [Fact]
    public void OnlyExactSchemaAndDecimalAreAccepted()
    {
        var id = Guid.NewGuid();
        var json = $$"""{"expectedAccountId":"{{id}}","policyType":"GlobalScoringThreshold","schemaVersion":1,"config":{"passThreshold":80.123456},"reason":"test"}""";
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(80.123456m, ScoringPolicyInput.Parse(doc.RootElement, "create").Threshold);
        foreach (var invalid in new[] { json.Replace("80.123456", "80.1234567"), json.Replace("80.123456", "101"), json.Replace("80.123456", "\"80\""), json.Replace("80.123456", "80,\"xp\":10"), json.Replace("80.123456", "80,\"passThreshold\":90"), json.Replace("GlobalScoringThreshold", "XP"), json.Replace("\"schemaVersion\":1", "\"schemaVersion\":2") })
        {
            using var bad = JsonDocument.Parse(invalid);
            Assert.Throws<UseCaseException>(() => ScoringPolicyInput.Parse(bad.RootElement, "create"));
        }
    }
}
