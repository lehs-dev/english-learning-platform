using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using EStudy.Application.Classroom;
using EStudy.Application.Common;
using EStudy.Application.Engagement.Planning;
using Microsoft.AspNetCore.DataProtection;

internal static class V2DiscoveryEndpoints
{
    private static readonly string[] Levels =
    [
        "A1",
        "A2",
        "B1",
        "B2",
        "C1",
        "C2",
    ];

    internal static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/classes", Classes).WithName("listClasses");
        api.MapGet(
                "/me/planning-options",
                async (PlanningService plans, CancellationToken ct) =>
                {
                    var targets = await plans.TargetsAsync(ct);
                    return Results.Ok(
                        new
                        {
                            currentLevels = targets.Keys.Select(level =>
                                Levels[level - 1]
                            ),
                            targetsByLevel = targets.ToDictionary(
                                pair => Levels[pair.Key - 1],
                                pair =>
                                    pair.Value.Select(level =>
                                        Levels[level - 1]
                                    )
                            ),
                            minutesPerDayOptions = PlanningService.MinutesPerDayOptions,
                        }
                    );
                }
            )
            .RequireAuthorization()
            .WithName("getPlanningOptions");
    }

    private static async Task<IResult> Classes(
        HttpContext context,
        ClassroomDirectory directory,
        IDataProtectionProvider protection,
        Guid? teacherId,
        long? topicId,
        string? cefr,
        string? q,
        string? cursor,
        int? limit,
        CancellationToken ct
    )
    {
        var size = limit ?? 20;
        var level = cefr is null ? 0 : Array.IndexOf(Levels, cefr) + 1;
        if (
            size is < 1 or > 100
            || topicId is <= 0
            || (cefr is not null && level == 0)
        )
            throw Invalid();
        q = q?.Trim() ?? "";
        var scope = JsonSerializer.Serialize(
            new
            {
                actor = context.User.FindFirstValue(ClaimTypes.NameIdentifier),
                teacherId,
                topicId,
                level,
                q,
            }
        );
        var protector = protection.CreateProtector(
            "EStudy.V2.OpenClasses",
            scope
        );
        long after = 0;
        if (cursor != null)
        {
            try
            {
                if (
                    !long.TryParse(protector.Unprotect(cursor), out after)
                    || after <= 0
                )
                    throw Invalid();
            }
            catch (CryptographicException)
            {
                throw Invalid();
            }
        }
        var rows = await directory.FindAsync(
            teacherId,
            topicId,
            (byte)level,
            q,
            after,
            size + 1,
            ct
        );
        return Results.Ok(
            new
            {
                items = rows.Take(size)
                    .Select(c => new
                    {
                        classId = c.ClassId.ToString(
                            System.Globalization.CultureInfo.InvariantCulture
                        ),
                        c.Title,
                        c.Description,
                        c.TopicName,
                        // The current classroom domain admits learners directly to open classes.
                        joinMode = "Direct",
                        minLevel = Levels[c.MinLevel - 1],
                        maxLevel = Levels[c.MaxLevel - 1],
                        c.TeacherId,
                        teacherName = c.DisplayName,
                        teacherAvatarUrl = c.AvatarUrl,
                        c.Learners,
                        c.Lessons,
                        c.Lectures,
                        c.Videos,
                        c.Questions,
                    }),
                nextCursor = rows.Count > size
                    ? protector.Protect(
                        rows[size - 1]
                            .ClassId.ToString(
                                System
                                    .Globalization
                                    .CultureInfo
                                    .InvariantCulture
                            )
                    )
                    : null,
            }
        );
    }

    private static UseCaseException Invalid() =>
        new(422, "validation.failed", "Invalid class filter or cursor.");
}
