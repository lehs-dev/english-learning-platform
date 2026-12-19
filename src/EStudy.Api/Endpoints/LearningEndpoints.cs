using EStudy.Application.Common;
using EStudy.Application.Engagement.Planning;
using EStudy.Application.Identity.Profiles;
using static V2Call;

internal static class LearningEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        V2EnrollmentEndpoints.MapReviewTools(api);
        EditorialEndpoints.Map(api);
        V2VocabularyEndpoints.MapEditorial(api);
        V2Call.Map(api, "getWorkspaceOptions", async c => new
        {
            alternative = await c.Get<WorkspaceService>()
                .AlternativeAsync(c.Command.User, c.Ct),
            stamp = c.Command.User.Stamp,
        });
        V2Call.Map(api, "switchWorkspace", async c =>
        {
            await c.Get<WorkspaceService>()
                .ChangeAsync(
                    c.Command.User,
                    c.Text("destination"),
                    c.Stamp,
                    c.Ct
                );
            return new { saved = true };
        });
        SuggestionEndpoints.Map(api);
        KnowledgeEndpoints.Map(api);
        V2Call.Map(api, "inviteAdmin", async c =>
        {
            await c.Get<AdminAccess>()
                .InviteAsync(
                    c.Actor,
                    c.Text("email"),
                    c.Text("handle"),
                    c.Text("displayName"),
                    c.Ref("groupId") ?? throw Invalid(),
                    c.Ct
                );
            return new { saved = true };
        });
        V2Call.Map(api, "listAdminInvites", async c => new
        {
            items = (
                await c.Get<AdminAccess>().PendingAsync(c.Actor, c.Ct)
            ).Select(x => new
            {
                id = Str(x.Id),
                x.DisplayName,
                expiresAt = Utc(x.ExpiresAt),
            }),
        });
        V2Call.Map(api, "revokeAdminInvite", async c =>
        {
            await c.Get<AdminAccess>().RevokeAsync(c.Actor, c.Id("id"), c.Ct);
            return new { saved = true };
        });
        V2Call.Map(api, "acceptAdminInvite", async c =>
        {
            await c.Get<AdminAccess>()
                .AcceptAsync(c.Text("token"), c.Text("password"), c.Ct);
            return new { saved = true };
        });
        V2Call.Map(api, "getStudySettings", async c =>
        {
            var p = await c.Get<AccountService>()
                .PreferencesAsync(c.Actor, c.Ct)
                ?? throw Missing();
            return new
            {
                preferences = new
                {
                    currentLevel = p.CurrentLevel.HasValue
                        ? Level(p.CurrentLevel.Value)
                        : null,
                    targetLevel = p.TargetLevel.HasValue
                        ? Level(p.TargetLevel.Value)
                        : null,
                    p.MinutesPerDay,
                    p.Accent,
                    p.InRanking,
                    p.AllowFriendRequests,
                    p.Stamp,
                },
            };
        });
        V2Call.Map(api, "saveStudySettings", async c =>
        {
            var service = c.Get<AccountService>();
            var p = await service.PreferencesAsync(c.Actor, c.Ct)
                ?? throw Missing();
            await service.SetPreferencesAsync(
                c.Actor,
                new(
                    p.CurrentLevel,
                    p.TargetLevel,
                    p.MinutesPerDay,
                    p.TimeZoneId,
                    c.Text("accent"),
                    p.Goal,
                    c.Flag("inRanking")!.Value,
                    c.Flag("allowFriendRequests")!.Value
                ),
                c.Stamp,
                c.Ct
            );
            return new { saved = true };
        });
        V2Call.Map(api, "getLearningSetup", async c =>
        {
            var options = await c.Get<PlanningService>()
                .AvailableAsync(c.Actor, c.Ct);
            return new
            {
                beginnerTargets = (
                    options.GetValueOrDefault((byte)0) ?? []
                ).Select(Level),
                free = !c.Command.User.Onboarded,
            };
        });
        V2Call.Map(api, "completeLearningSetup", async c =>
        {
            if (c.Text("mode") == "Free")
            {
                if (c.Command.User.Onboarded)
                    throw new UseCaseException(
                        409,
                        "resource.changed",
                        "Profile already exists."
                    );
                var minutes = (
                    await c.Get<IPlanningStore>().SettingsAsync(c.Ct)
                ).MinutesPerDayOptions.Min();
                await c.Get<AccountService>()
                    .SetPreferencesAsync(
                        c.Actor,
                        new(null, null, minutes),
                        null,
                        c.Ct
                    );
            }
            else
            {
                var minutes = c.Int("minutesPerDay") ?? throw Invalid();
                if (minutes is < 5 or > 480)
                    throw Invalid();
                await c.Get<PlanningService>()
                    .SetupAsync(
                        c.Actor,
                        0,
                        Number(c.Text("targetLevel")),
                        (short)minutes,
                        c.Optional("expectedStamp") == null ? null : c.Stamp,
                        c.Ct
                    );
            }
            return new { saved = true };
        });
    }
}
