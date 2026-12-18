using EStudy.Application.Social;
using Microsoft.Extensions.DependencyInjection;
using static PlatformAssert;

internal static class SocialChecks
{
    internal static async Task RunAsync(
        IServiceProvider app,
        PlatformUsers users,
        CancellationToken ct
    )
    {
        var learner = users.Learner;
        var friend = users.Friend;
        var social = app.GetRequiredService<SocialService>();
        var invitation = await social.RequestAsync(learner, friend, ct);
        var accepted = await social.AcceptAsync(
            friend,
            learner,
            invitation.Stamp,
            ct
        );
        var client = Guid.NewGuid();
        var message = await social.SendAsync(
            learner,
            friend,
            client,
            "Hello",
            ct
        );
        Check(
            message.Id
                == (
                    await social.SendAsync(learner, friend, client, "Hello", ct)
                ).Id
                && (
                    await social.ReadAsync(friend, learner, message.Id, ct)
                ).ReadAt != null,
            "friend pair, replay and recipient read receipt"
        );
        await social.RemoveAsync(learner, friend, accepted.Stamp, ct);
        await Denied(
            () => social.SendAsync(learner, friend, client, "Hello", ct),
            "social.not_friends"
        );
        await Denied(
            () => social.ReadAsync(friend, learner, message.Id, ct),
            "social.not_friends"
        );
        await Denied(
            () => social.HistoryAsync(friend, learner, null, 10, ct),
            "social.not_friends"
        );
    }
}
