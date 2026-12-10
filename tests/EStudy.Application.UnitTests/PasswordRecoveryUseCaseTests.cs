using EStudy.Application.Common;
using EStudy.Application.Identity;
using Xunit;

namespace EStudy.Application.UnitTests;

public sealed class PasswordRecoveryUseCaseTests
{
    private readonly FakeAccess access = new();
    private readonly FakeDelivery delivery = new();
    private PasswordRecoveryUseCases UseCases => new(access, delivery);

    [Fact]
    public async Task Eligible_request_delivers_link_to_the_account_email()
    {
        access.Link = new(Guid.NewGuid(), "learner@example.test", "reset-token");
        await UseCases.RequestAsync(" learner@example.test ", default);
        Assert.Equal("learner@example.test", access.RequestedEmail);
        Assert.Equal(access.Link, Assert.Single(delivery.Links));
    }

    [Fact]
    public async Task Unknown_or_throttled_request_returns_without_delivery()
    {
        await UseCases.RequestAsync("unknown@example.test", default);
        Assert.Empty(delivery.Links);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid")]
    public async Task Invalid_email_is_rejected_without_access(string? email)
    {
        var error = await Assert.ThrowsAsync<UseCaseException>(() => UseCases.RequestAsync(email, default));
        Assert.Equal("identity.invalid_email", error.Code);
        Assert.Null(access.RequestedEmail);
    }

    [Theory]
    [InlineData("short", "short", "identity.invalid_password")]
    [InlineData("Aa1!test", "Aa1!other", "identity.password_mismatch")]
    public async Task Invalid_password_or_confirmation_never_reaches_reset(string password, string confirmation, string code)
    {
        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            UseCases.ResetAsync(new(Guid.NewGuid(), "valid-shape", password, confirmation), default));
        Assert.Equal(code, error.Code);
        Assert.Equal(0, access.ResetCalls);
        Assert.Empty(delivery.Changed);
    }

    [Fact]
    public async Task Empty_token_is_rejected_without_reset()
    {
        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            UseCases.ResetAsync(new(Guid.NewGuid(), "", "Aa1!test", "Aa1!test"), default));
        Assert.Equal("identity.invalid_reset", error.Code);
        Assert.Equal(0, access.ResetCalls);
    }

    [Fact]
    public async Task Rejected_or_stale_reset_does_not_send_notice()
    {
        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            UseCases.ResetAsync(new(Guid.NewGuid(), "bad-token", "Aa1!test", "Aa1!test"), default));
        Assert.Equal("identity.invalid_reset", error.Code);
        Assert.Empty(delivery.Changed);
    }

    [Fact]
    public async Task Successful_reset_sends_notice_only_after_access_commits()
    {
        access.ChangedEmail = "learner@example.test";
        var id = Guid.NewGuid();
        await UseCases.ResetAsync(new(id, "reset-token", "Aa1!test", "Aa1!test"), default);
        Assert.Equal(id, access.ResetUser);
        Assert.Equal(1, access.ResetCalls);
        Assert.Equal("learner@example.test", Assert.Single(delivery.Changed));
    }

    private sealed class FakeAccess : IPasswordRecoveryAccess
    {
        public string? RequestedEmail { get; private set; }
        public PasswordResetLink? Link { get; set; }
        public string? ChangedEmail { get; set; }
        public Guid ResetUser { get; private set; }
        public int ResetCalls { get; private set; }

        public Task<PasswordResetLink?> RequestResetAsync(string email, CancellationToken ct)
        {
            RequestedEmail = email;
            return Task.FromResult(Link);
        }

        public Task<string?> ResetAsync(Guid userId, string token, string password, CancellationToken ct)
        {
            ResetCalls++;
            ResetUser = userId;
            return Task.FromResult(ChangedEmail);
        }
    }

    private sealed class FakeDelivery : IPasswordRecoveryDelivery
    {
        public List<PasswordResetLink> Links { get; } = [];
        public List<string> Changed { get; } = [];

        public Task SendResetLinkAsync(PasswordResetLink reset, CancellationToken ct)
        {
            Links.Add(reset);
            return Task.CompletedTask;
        }

        public Task SendChangedNoticeAsync(string email, CancellationToken ct)
        {
            Changed.Add(email);
            return Task.CompletedTask;
        }
    }
}
