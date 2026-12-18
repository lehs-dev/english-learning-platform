using EStudy.Application.Common;
using EStudy.Application.Engagement.Planning;
using EStudy.Domain.Engagement.Planning;
using static V2Call;

internal static class V2PlanningEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "createPlan", async c =>
        {
            var p = await c.Get<PlanningService>()
                .SetupAsync(
                    c.Actor,
                    Number(c.Text("currentLevel")),
                    Number(c.Text("targetLevel")),
                    checked((short)c.Int("minutesPerDay")!.Value),
                    c.Optional("expectedStamp") == null ? null : c.Stamp,
                    c.Ct
                );
            c.Status = 201;
            return Plan(c, p, await Tasks(c, p.Id));
        });
        V2Call.Map(api, "getDay", c => Today(c, false));
        V2Call.Map(api, "checkIn", c => Today(c, true));
        V2Call.Map(api, "listTasks", async c =>
        {
            long? id = c.Query("planId") is string s ? Parse(s) : null;
            var today = c.Command.Today;
            var from = c.Query("from") is { } f ? Date(f) : DateOnly.MinValue;
            var to = c.Query("to") is { } t ? Date(t) : DateOnly.MaxValue;
            if (from >= to)
                throw Invalid();
            var tasks = (await Tasks(c, id))
                .Where(x =>
                    x.StudyDate >= from
                    && x.StudyDate < to
                    && (
                        c.Query("filter") switch
                        {
                            null => true,
                            "Today" => x.StudyDate == today,
                            "Overdue" or "Upcoming" or "Early" or "Exempt" =>
                                Timing(x, today) == c.Query("filter"),
                            _ => throw Invalid(),
                        }
                    )
                )
                .ToList();
            var summary = new PlanProgress(today, tasks);
            var (items, nextCursor) = c.Slice(tasks.Select(t => Row(t, today)));
            return new
            {
                items,
                nextCursor,
                summary.AsOf,
                summary.Total,
                summary.Completed,
                summary.Percent,
            };
        });
        V2Call.Map(api, "finishPlan", async c =>
        {
            var active = await c.Get<IPlanningStore>()
                .ActiveAsync(c.Actor, c.Ct);
            if (active?.Id != c.Id("planId"))
                throw Missing();
            var plan = await c.Get<PlanningService>()
                .FinishAsync(c.Actor, c.Stamp, c.Ct);
            return Plan(c, plan, await Tasks(c, plan.Id));
        });
        V2Call.Map(api, "getXp", async c =>
        {
            var studyDate = c.Query("date") is { } date
                ? Date(date)
                : c.Command.Today;
            var summary = await c.Get<XpService>().LevelAsync(c.Actor, c.Ct);
            var levelNo = XpAward.AccountLevel(summary.TotalXp);
            return new
            {
                studyDate,
                summary.TotalXp,
                levelNo,
                label = $"Cấp {levelNo}",
                entries = (await History(c, studyDate)).Select(Entry),
            };
        });
        V2Call.Map(api, "getLeaderboard", async c =>
        {
            var period = c.Query("period");
            var date = c.Command.Today;
            var from = period switch
            {
                "Week" => date.AddDays(-(((int)date.DayOfWeek + 6) % 7)),
                "Month" => new DateOnly(date.Year, date.Month, 1),
                _ => throw Invalid(),
            };
            var to = period == "Week" ? from.AddDays(7) : from.AddMonths(1);
            var (items, nextCursor) = c.Slice(
                await c.Get<IPlanningStore>()
                    .RanksAsync(c.Actor, from, to, c.Ct)
            );
            return new
            {
                period,
                from,
                to,
                items,
                nextCursor,
            };
        });
        V2Call.Map(api, "getPlanningSettings", async c =>
            await c.Get<IPlanningStore>().SettingsAsync(c.Ct)
        );
        V2Call.Map(api, "setPlanningSettings", async c =>
            await c.Get<PlanningService>()
                .ConfigureAsync(
                    c.Actor,
                    c.Body.GetProperty("minutesPerDayOptions")
                        .EnumerateArray()
                        .Select(v => v.GetInt16())
                        .ToArray(),
                    c.Stamp,
                    c.Ct
                )
        );
        V2Call.Map(api, "reverseXp", async c =>
        {
            c.Status = 201;
            return Entry(
                await c.Get<XpService>()
                    .ReverseAsync(
                        c.Actor,
                        c.Id("grantId"),
                        c.Key,
                        c.Text("reason"),
                        c.Ct
                    )
            );
        });
    }

    internal static Task<IReadOnlyList<XpAward>> History(
        V2Call c,
        DateOnly date
    ) => c.Get<IXpStore>().HistoryAsync(c.Actor, date, c.Ct);

    internal static Task<IReadOnlyList<TaskProgress>> Tasks(
        V2Call c,
        long? id
    ) => c.Get<IPlanningStore>().ProgressAsync(c.Actor, id, c.Ct);

    internal static object Entry(XpAward x) =>
        new
        {
            eventId = Str(x.Id),
            x.Kind,
            x.Points,
            x.StudyDate,
            awardedAt = Utc(x.AwardedAt),
            lessonId = Str(x.LessonId),
            originalGrantId = Str(x.OriginalGrantId),
        };

    private static async Task<object?> Today(V2Call c, bool check)
    {
        var date = c.Command.Today;
        if (check && Date(c.Text("expectedDate")) != date)
            throw new UseCaseException(
                409,
                "day.changed",
                "Reload today's schedule."
            );
        var before = check
            ? (await History(c, date)).Select(x => x.Id).ToHashSet()
            : [];
        var schedule = await c.Get<PlanningService>()
            .TodayAsync(c.Actor, check, c.Ct);
        if (schedule.Day.StudyDate != date)
            throw new UseCaseException(409, "day.changed", "Refresh your day.");
        var all = await Tasks(c, null);
        var events = await History(c, date);
        var day = new
        {
            studyDate = date,
            utcOffset = "+07:00",
            checkedInAt = Utc(schedule.Day.CheckedInAt),
            streakDays = schedule.Streak,
            plan = Plan(c, schedule.Plan, all),
            upcomingPlan = Plan(c, schedule.UpcomingPlan, all),
            tasks = all.Where(t => t.StudyDate == date)
                .Select(t => Row(t, date)),
            checkInAwarded = events.Any(x => x.Kind == "CheckIn"),
            dailyPlanAwarded = events.Any(x => x.Kind == "DailyPlan"),
        };
        return check
            ? new
            {
                day,
                xpAwarded = schedule.Awarded,
                grants = events
                    .Where(x => !before.Contains(x.Id))
                    .Select(Entry),
            }
            : day;
    }

    private static object? Plan(
        V2Call c,
        StudyPlan? p,
        IReadOnlyList<TaskProgress> tasks
    )
    {
        if (p == null)
            return null;
        var rows = tasks.Where(t => !t.Exempt && t.PlanId == p.Id).ToList();
        var end = rows.Select(r => r.StudyDate)
            .DefaultIfEmpty(p.StartsOn)
            .Max();
        return new
        {
            planId = Str(p.Id),
            pathId = Str(p.PathId),
            p.StartsOn,
            startLevel = Level(p.StartLevel),
            goalLevel = Level(p.GoalLevel),
            p.DailyMinutes,
            totalMinutes = rows.Sum(r => r.BudgetMinutes),
            scheduledDays = rows.Count == 0
                ? 0
                : end.DayNumber - p.StartsOn.DayNumber + 1,
            estimatedEndDate = end,
            state = p.StartsOn > c.Command.Today && p.State == "Active"
                ? "Scheduled"
                : p.State,
            p.Stamp,
        };
    }

    private static string Timing(TaskProgress t, DateOnly day) =>
        t.Exempt ? "Exempt"
        : t.CompletedOn is { } whenDone
            ? whenDone < t.StudyDate ? "Early"
                : whenDone == t.StudyDate ? "OnTime"
                : "Late"
        : t.StudyDate == day ? "Today"
        : t.StudyDate < day ? "Overdue"
        : "Upcoming";

    private static object Row(TaskProgress t, DateOnly day) =>
        new
        {
            studyTaskId = Str(t.StudyTaskId),
            planId = Str(t.PlanId),
            lessonId = Str(t.LessonId),
            t.Title,
            t.StudyDate,
            t.SortNo,
            t.BudgetMinutes,
            replacesTaskId = Str(t.ReplacesTaskId),
            t.Stamp,
            completedAttemptId = Str(t.CompletedAttemptId),
            completedAt = Utc(t.CompletedAt),
            t.CompletedOn,
            timing = Timing(t, day),
        };
}
