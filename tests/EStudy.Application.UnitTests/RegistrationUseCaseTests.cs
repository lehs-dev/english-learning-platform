using EStudy.Application.Common;
using EStudy.Application.Identity;
using Xunit;

namespace EStudy.Application.UnitTests;

public sealed class RegistrationUseCaseTests
{
    private readonly FakeAccess access = new();
    private readonly FakeDelivery delivery = new();
    private RegistrationUseCases UseCases => new(access, delivery);

    [Fact]
    public async Task Valid_registration_trims_email_and_optional_display_name_and_delivers()
    {
        await UseCases.RegisterAsync(new(" learner@example.test ", "Aa1!test", "Aa1!test", " Minh "), default);
        Assert.Equal("learner@example.test", access.Input!.Email);
        Assert.Equal("Minh", access.Input.DisplayName);
        Assert.Single(delivery.Messages);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Display_name_is_optional(string? name)
    {
        await UseCases.RegisterAsync(new("learner@example.test", "Aa1!test", "Aa1!test", name), default);
        Assert.Null(access.Input!.DisplayName);
    }

    [Theory]
    [InlineData("Aa1!tes")]
    [InlineData("aa1!test")]
    [InlineData("AA1!TEST")]
    [InlineData("Aa!!test")]
    [InlineData("Aa12test")]
    public async Task Invalid_password_does_not_create_account(string password)
    {
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            UseCases.RegisterAsync(new("learner@example.test", password, password, null), default));
        Assert.Equal("identity.invalid_password", ex.Code);
        Assert.Null(access.Input);
        Assert.Empty(delivery.Messages);
    }

    [Fact]
    public async Task Mismatched_confirmation_is_rejected_before_storage()
    {
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            UseCases.RegisterAsync(new("learner@example.test", "Aa1!test", "Aa1!other", null), default));
        Assert.Equal("identity.password_mismatch", ex.Code);
        Assert.Null(access.Input);
    }

    [Fact]
    public async Task Duplicate_and_unknown_resend_do_not_send_mail_or_expose_account()
    {
        access.Duplicate = true;
        await UseCases.RegisterAsync(new("learner@example.test", "Aa1!test", "Aa1!test", null), default);
        await UseCases.ResendAsync("unknown@example.test", default);
        Assert.Empty(delivery.Messages);
    }

    [Fact]
    public async Task Invalid_token_is_rejected()
    {
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => UseCases.ConfirmAsync(Guid.NewGuid(), "bad", default));
        Assert.Equal("identity.invalid_confirmation", ex.Code);
    }

    private sealed class FakeAccess : IRegistrationAccess
    {
        public LearnerRegistration? Input { get; private set; }
        public bool Duplicate { get; set; }
        public Task<EmailConfirmation?> RegisterLearnerAsync(LearnerRegistration input, CancellationToken ct)
        {
            Input = input;
            return Task.FromResult<EmailConfirmation?>(Duplicate ? null : new(Guid.NewGuid(), input.Email, "fake-token"));
        }
        public Task<EmailConfirmation?> GetConfirmationAsync(string email, CancellationToken ct) =>
            Task.FromResult<EmailConfirmation?>(null);
        public Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken ct) => Task.FromResult(false);
    }

    private sealed class FakeDelivery : IConfirmationDelivery
    {
        public List<EmailConfirmation> Messages { get; } = [];
        public Task SendAsync(EmailConfirmation confirmation, CancellationToken ct)
        {
            Messages.Add(confirmation);
            return Task.CompletedTask;
        }
    }
}
