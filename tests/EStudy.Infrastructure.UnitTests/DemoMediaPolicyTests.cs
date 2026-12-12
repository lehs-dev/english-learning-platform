using EStudy.Application.Common;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.UnitTests;

public sealed class DemoMediaPolicyTests
{
    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "EStudy.Tests";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Theory]
    [InlineData("Development", null, "localhost", "EStudyFixture", false)]
    [InlineData("Development", "false", "localhost", "EStudyFixture", false)]
    [InlineData("Production", "true", "localhost", "EStudyFixture", false)]
    [InlineData("Staging", "true", "localhost", "EStudyFixture", false)]
    [InlineData("Development", "true", "remote.invalid", "EStudyFixture", false)]
    [InlineData("Development", "true", "localhost", "OtherDatabase", false)]
    [InlineData("Development", "true", "localhost", "EStudyFixture", true)]
    public void RequiresExplicitDevelopmentAndLocalStudyDatabase(
        string environment, string? enabled, string server, string database, bool expected)
    {
        var values = new Dictionary<string, string?>();
        if (enabled is not null)
            values["DevelopmentMedia:Enabled"] = enabled;
        var config = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        using var db = new StudyDbContext(new DbContextOptionsBuilder<StudyDbContext>()
            .UseSqlServer($"Server={server};Database={database};Integrated Security=true;TrustServerCertificate=true").Options);
        var policy = new DemoMediaPolicy(config, new TestEnvironment { EnvironmentName = environment }, db);
        Assert.Equal(expected, policy.Enabled);
        if (expected)
            policy.RequireEnabled();
        else
            Assert.Equal(503, Assert.Throws<UseCaseException>(() => policy.RequireEnabled()).Status);
    }
}
