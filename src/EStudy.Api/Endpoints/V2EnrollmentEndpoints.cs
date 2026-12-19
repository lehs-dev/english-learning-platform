using System.Text.Json;
using EStudy.Application.Catalog;
using EStudy.Application.Classroom;
using EStudy.Application.Identity.Profiles;
using EStudy.Domain.Classroom;
using static V2Call;

internal static class V2EnrollmentEndpoints
{
    private static IEnrollmentQueries Q(V2Call c) =>
        c.Get<IEnrollmentQueries>();

    private static ClassroomService S(V2Call c) => c.Get<ClassroomService>();

    private static ClassroomDirectory D(V2Call c) =>
        c.Get<ClassroomDirectory>();

    private static long Id(V2Call c) => c.Id("classId");

    private static async Task<TeachingClass> Load(V2Call c, bool own = false)
    {
        var row = await c.Get<IClassroomStore>().FindAsync(Id(c), c.Ct)
            ?? throw Missing();
        if (own && row.TeacherId != c.Actor)
            throw Missing();
        return row;
    }

    private static object? Review(ClassReview? r) =>
        r == null
            ? null
            : new
            {
                reviewId = Str(r.Id),
                classId = Str(r.ClassId),
                r.RoundNo,
                r.Outcome,
                r.IsCurrent,
                r.Reason,
                submittedAt = Utc(r.SubmittedAt),
                decidedAt = Utc(r.DecidedAt),
                r.Stamp,
            };

    private static object Section(ClassSection s) =>
        new
        {
            s.SectionKey,
            classId = Str(s.ClassId),
            s.Title,
            s.SortNo,
        };

    private static object Enrollment(Admission e) =>
        new
        {
            enrollmentId = Str(e.Id),
            classId = Str(e.ClassId),
            e.LearnerId,
            state = e.State == "Readmitted" ? "Left" : e.State,
            joinedAt = Utc(e.JoinedAt),
            endedAt = Utc(e.EndedAt),
            e.Stamp,
        };

    private static async Task<Dictionary<string, object?>> Details(
        V2Call c,
        TeachingClass row,
        bool managed
    )
    {
        var store = c.Get<IClassroomStore>();
        var current = await store.CurrentAsync(row.Id, c.Ct);
        var state = row.EffectiveState(
            current,
            await store.TeacherActiveAsync(row.TeacherId, c.Ct)
        );
        var enrollment =
            c.Actor == Guid.Empty
                ? null
                : (
                    await Q(c).AdmissionsAsync(c.Actor, row.Id, c.Ct)
                ).SingleOrDefault();
        if (
            !managed
            && state != "Open"
            && !(state == "Closed" && enrollment?.State == "Active")
        )
            throw Missing();
        var policy = await Q(c).PolicyAsync(row.Id, c.Ct);
        var teacher = await c.Get<IProfileStore>()
            .AccountAsync(row.TeacherId, c.Ct)
            ?? throw Missing();
        var topic = await c.Get<ICatalogStore>().TopicAsync(row.TopicId, c.Ct)
            ?? throw Missing();
        var card = (
            await D(c).OpenClassesAsync(row.TeacherId, c.Ct)
        ).SingleOrDefault(x => x.ClassId == row.Id);
        var counts = card is not null
            ? new ClassMaterialCounts(
                card.Lessons,
                card.Lectures,
                card.Videos,
                card.Questions
            )
            : await store.MaterialAsync(
                row.Id,
                !managed || state is not ("Draft" or "Pending" or "Returned"),
                c.Ct
            );
        var dto = new Dictionary<string, object?>
        {
            ["classId"] = Str(row.Id),
            ["title"] = row.Title,
            ["description"] = row.Description,
            ["topicName"] = topic.Name,
            ["joinMode"] = policy.JoinMode,
            ["minLevel"] = Level(row.MinLevel),
            ["maxLevel"] = Level(row.MaxLevel),
            ["teacherId"] = row.TeacherId,
            ["teacherName"] = teacher.DisplayName,
            ["teacherAvatarUrl"] = teacher.AvatarUrl,
            ["learners"] = card?.Learners
                ?? (await Q(c).AdmissionsAsync(null, row.Id, c.Ct)).Count(x =>
                    x.State == "Active"
                ),
            ["lessons"] = counts.Lessons,
            ["lectures"] = counts.Lectures,
            ["videos"] = counts.Videos,
            ["questions"] = counts.Questions,
            ["effectiveState"] = state,
        };
        if (managed)
        {
            dto["gate"] = row.Gate;
            dto["currentReview"] = Review(current);
            dto["hasJoinCode"] = policy.Hash != null;
            dto["stamp"] = row.Stamp;
            dto["topicId"] = Str(row.TopicId);
            dto["sections"] = (await Q(c).SectionsAsync(row.Id, c.Ct)).Select(
                Section
            );
        }
        else
        {
            dto["teacher"] = (await D(c).TeachersAsync(c.Ct)).SingleOrDefault(
                x => x.TeacherId == row.TeacherId
            ) ?? throw Missing();
            dto["enrollment"] =
                enrollment == null ? null : Enrollment(enrollment);
            dto["allowedActions"] =
                row.TeacherId == c.Actor ? Array.Empty<string>()
                : enrollment?.State == "Active" ? new[] { "Study", "Leave" }
                : enrollment?.State is "Pending" or "Removed"
                    ? Array.Empty<string>()
                : new[]
                {
                    policy.JoinMode switch
                    {
                        "Code" => "EnterCode",
                        "Approval" => "RequestJoin",
                        _ => "Enroll",
                    },
                };
        }
        return dto;
    }

    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "listTeachers", async c =>
        {
            var teachers = await D(c).TeachersAsync(c.Ct);
            var topic = c.Query("topicId") is { } s ? Parse(s) : (long?)null;
            var level = c.Query("cefr") is { } l ? Number(l) : (byte)0;
            var ids =
                topic == null && level == 0
                    ? null
                    : (
                        await D(c)
                            .FindAsync(
                                null,
                                topic,
                                level,
                                "",
                                0,
                                int.MaxValue,
                                c.Ct
                            )
                    )
                        .Select(r => r.TeacherId)
                        .ToHashSet();
            return c.Page(
                teachers.Where(t =>
                    (ids == null || ids.Contains(t.TeacherId))
                    && t.DisplayName.Contains(
                        c.Query("q")?.Trim() ?? "",
                        StringComparison.OrdinalIgnoreCase
                    )
                )
            );
        });
        V2Call.Map(api, "getTeacher", async c =>
            (await D(c).TeachersAsync(c.Ct)).SingleOrDefault(x =>
                x.TeacherId == Guid.Parse(c.Route("teacherId"))
            ) ?? throw Missing()
        );
        V2Call.Map(api, "getClass", async c =>
            await Details(c, await Load(c), false)
        );
        V2Call.Map(
            api,
            "enroll",
            async c =>
            {
                var e = await c.Get<AdmissionService>()
                    .EnrollAsync(c.Actor, Id(c), c.Optional("code"), c.Ct);
                c.Status = e.State == "Pending" ? 202 : 201;
                return Enrollment(e);
            },
            async (c, receipt) =>
            {
                using var json = JsonDocument.Parse(receipt.Body);
                await c.Get<AdmissionService>()
                    .RequireEnrollmentAsync(
                        c.Actor,
                        Id(c),
                        Parse(
                            json.RootElement.GetProperty("enrollmentId")
                                .GetString()!
                        ),
                        false,
                        c.Ct
                    );
            }
        );
        V2Call.Map(
            api,
            "leaveClass",
            async c =>
                Enrollment(
                    await c.Get<AdmissionService>()
                        .LeaveAsync(
                            c.Actor,
                            Id(c),
                            Parse(c.Text("enrollmentId")),
                            c.Stamp,
                            c.Ct
                        )
                ),
            (c, _) =>
                c.Get<AdmissionService>()
                    .RequireEnrollmentAsync(
                        c.Actor,
                        Id(c),
                        Parse(c.Text("enrollmentId")),
                        true,
                        c.Ct
                    )
        );
        V2Call.Map(api, "listEnrollments", async c =>
            c.Page(
                (await Q(c).AdmissionsAsync(c.Actor, null, c.Ct))
                    .Where(e =>
                        c.Query("state") == null || c.Query("state") == e.State
                    )
                    .Select(Enrollment)
            )
        );
        V2Call.Map(api, "getClassProgress", async c =>
        {
            var p = await D(c).ProgressAsync(c.Actor, Id(c), c.Ct);
            var membership = (
                await Q(c).AdmissionsAsync(c.Actor, Id(c), c.Ct)
            ).SingleOrDefault() ?? throw Missing();
            var activity = await Q(c).ActivityAsync(c.Actor, Id(c), c.Ct);
            var lessons = p
                .Lessons.Select(l =>
                {
                    var last = activity.FirstOrDefault(x =>
                        x.LessonId == l.LessonId
                    );
                    var done = activity.LastOrDefault(x =>
                        x.LessonId == l.LessonId && x.CompletedAt != null
                    );
                    return new
                    {
                        lessonId = Str(l.LessonId),
                        versionId = Str(l.VersionId),
                        l.Title,
                        l.SortNo,
                        l.SectionKey,
                        l.SectionTitle,
                        l.SectionSortNo,
                        firstCompletedAt = Utc(done?.CompletedAt),
                        lastAttemptId = Str(last?.Id),
                        lastVersionId = Str(last?.VersionId),
                        completedVersionId = Str(done?.VersionId),
                        lastOpenedVersionId = Str(last?.VersionId),
                        hasNewVersion = last != null
                            && last.VersionId != l.VersionId,
                        cursorNo = last?.CursorNo,
                        lastActivityAt = Utc(last?.UpdatedAt),
                    };
                })
                .ToList();
            var completed = lessons.Count(x => x.firstCompletedAt != null);
            return new
            {
                classId = Str(p.ClassId),
                enrollmentId = Str(membership.Id),
                p.Total,
                completed,
                percent = p.Total == 0
                    ? 0
                    : Math.Round(100m * completed / p.Total, 2),
                latestLessonId = Str(activity.FirstOrDefault()?.LessonId),
                lessons,
            };
        });
        V2Call.Map(api, "listManagedClasses", async c =>
        {
            var all = new List<object>();
            foreach (var row in await Q(c).OwnedAsync(c.Actor, c.Ct))
            {
                if (
                    !row.Title.Contains(
                        c.Query("q")?.Trim() ?? "",
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                    continue;
                var details = await Details(c, row, true);
                if (
                    c.Query("state") == null
                    || c.Query("state") == details["effectiveState"]?.ToString()
                )
                    all.Add(details);
            }
            return c.Page(all);
        });
        V2Call.Map(api, "createClass", async c =>
        {
            var row = await S(c)
                .CreateAsync(
                    c.Actor,
                    Parse(c.Text("topicId")),
                    c.Text("title"),
                    c.Text("description"),
                    Number(c.Text("minLevel")),
                    Number(c.Text("maxLevel")),
                    c.Ct
                );
            await Q(c).SetPolicyAsync(row.Id, c.Text("joinMode"), null, c.Ct);
            c.Status = 201;
            return await Details(
                c,
                (await Q(c).OwnedAsync(c.Actor, c.Ct)).Single(x =>
                    x.Id == row.Id
                ),
                true
            );
        });
        V2Call.Map(api, "patchClass", async c =>
        {
            var old = await Load(c, true);
            var row = await S(c)
                .EditAsync(
                    c.Actor,
                    old.Id,
                    c.Stamp,
                    c.Ref("topicId") ?? old.TopicId,
                    c.Optional("title") ?? old.Title,
                    c.Optional("description") ?? old.Description,
                    Number(c.Optional("minLevel") ?? Level(old.MinLevel)),
                    Number(c.Optional("maxLevel") ?? Level(old.MaxLevel)),
                    c.Ct
                );
            if (
                c.Optional("joinMode") is { } mode
                && mode != (await Q(c).PolicyAsync(row.Id, c.Ct)).JoinMode
            )
                await Q(c).SetPolicyAsync(row.Id, mode, null, c.Ct);
            return await Details(
                c,
                (await Q(c).OwnedAsync(c.Actor, c.Ct)).Single(x =>
                    x.Id == row.Id
                ),
                true
            );
        });
        V2Call.Map(api, "submitClass", async c =>
        {
            c.Status = 201;
            return Review(
                await S(c).SubmitAsync(c.Actor, Id(c), c.Stamp, c.Ct)
            );
        });
        V2Call.Map(api, "setClassGate", async c =>
            await Details(
                c,
                await S(c)
                    .SetGateAsync(
                        c.Actor,
                        Id(c),
                        c.Stamp,
                        c.Text("gate"),
                        c.Ct
                    ),
                true
            )
        );
        V2Call.Map(api, "addSection", async c =>
        {
            c.Status = 201;
            return Section(
                await S(c)
                    .AddSectionAsync(
                        c.Actor,
                        Id(c),
                        c.Text("title"),
                        c.Int("sortNo")!.Value,
                        c.Ct
                    )
            );
        });
        V2Call.Map(api, "listClassReviews", async c =>
            c.Page(
                (await Q(c).ReviewsAsync(c.Ct))
                    .Where(x =>
                        (
                            c.Query("state") == null
                            || x.Outcome == c.Query("state")
                        )
                        && (
                            c.Query("classId") == null
                            || Str(x.ClassId) == c.Query("classId")
                        )
                    )
                    .Select(Review)
            )
        );
        V2Call.Map(api, "decideClassReview", async c =>
            Review(
                await S(c)
                    .DecideAsync(
                        c.Actor,
                        Id(c),
                        c.Id("reviewId"),
                        c.Stamp,
                        c.Text("decision") == "Approve",
                        c.Optional("reason"),
                        c.Ct
                    )
            )
        );
        V2Call.Map(api, "setClassVisibility", async c =>
            await Details(
                c,
                await S(c)
                    .SetHiddenAsync(
                        c.Actor,
                        Id(c),
                        c.Stamp,
                        c.Flag("hidden")!.Value,
                        c.Text("reason"),
                        c.Ct
                    ),
                true
            )
        );
        V2Call.Map(
            api,
            "issueClassCode",
            async c =>
            {
                var code = await c.Get<AdmissionService>()
                    .IssueAsync(c.Actor, Id(c), c.Stamp, c.Ct);
                return new
                {
                    code,
                    (await Q(c).OwnedAsync(c.Actor, c.Ct))
                        .Single(x => x.Id == Id(c))
                        .Stamp,
                };
            },
            (c, _) =>
                c.Get<AdmissionService>()
                    .RequireIssuerAsync(c.Actor, Id(c), c.Ct)
        );
        V2Call.Map(api, "decideEnrollment", async c =>
            Enrollment(
                await c.Get<AdmissionService>()
                    .DecideAsync(
                        c.Actor,
                        Id(c),
                        Guid.Parse(c.Route("learnerId")),
                        c.Text("action"),
                        c.Optional("reason"),
                        c.Stamp,
                        c.Ct
                    )
            )
        );
        V2Call.Map(api, "listEnrollmentRequests", c => Roster(c, true));
        V2Call.Map(api, "listClassLearners", c => Roster(c, false));
    }

    internal static void MapReviewTools(RouteGroupBuilder api)
    {
        V2Call.Map(api, "listRemovedLearners", c => Roster(c, false, true));
        V2Call.Map(api, "getClassReviewDetail", async c =>
        {
            var row = await Load(c);
            var d = await Details(c, row, true);
            return new[]
            {
                "stamp",
                "title",
                "teacherName",
                "description",
                "topicName",
                "minLevel",
                "maxLevel",
                "joinMode",
                "lessons",
            }.ToDictionary(k => k, k => d[k]);
        });
    }

    private static async Task<object?> Roster(
        V2Call c,
        bool pending,
        bool removed = false
    )
    {
        await Load(c, true);
        await D(c).RosterAsync(c.Actor, Id(c), c.Ct);
        var items = new List<object>();
        foreach (
            var row in (await Q(c).AdmissionsAsync(null, Id(c), c.Ct)).Where(
                x =>
                    x.State
                    == (
                        removed ? "Removed"
                        : pending ? "Pending"
                        : "Active"
                    )
            )
        )
        {
            var p = await c.Get<IProfileStore>()
                .AccountAsync(row.LearnerId, c.Ct);
            if (
                p == null
                || p.State != "Active"
                || !p.DisplayName.Contains(
                    c.Query("q")?.Trim() ?? "",
                    StringComparison.OrdinalIgnoreCase
                )
            )
                continue;
            if (removed)
                items.Add(
                    new
                    {
                        row.LearnerId,
                        p.DisplayName,
                        row.Stamp,
                    }
                );
            else if (pending)
                items.Add(
                    new
                    {
                        row.LearnerId,
                        p.DisplayName,
                        p.AvatarUrl,
                        requestedAt = Utc(row.RequestedAt),
                        row.Stamp,
                    }
                );
            else
            {
                var progress = await c.Get<IClassroomQueries>()
                    .ProgressAsync(row.LearnerId, Id(c), c.Ct);
                var activity = await Q(c)
                    .ActivityAsync(row.LearnerId, Id(c), c.Ct);
                var completedLessons = progress.Count(l =>
                    activity.Any(a =>
                        a.LessonId == l.LessonId && a.CompletedAt != null
                    )
                );
                items.Add(
                    new
                    {
                        row.LearnerId,
                        p.DisplayName,
                        p.AvatarUrl,
                        completedLessons,
                        totalLessons = progress.Count,
                        progressPct = progress.Count == 0
                            ? 0
                            : Math.Round(
                                100m * completedLessons / progress.Count,
                                2
                            ),
                        lastClassActivityAt = Utc(
                            activity.FirstOrDefault()?.UpdatedAt
                        ),
                        row.Stamp,
                    }
                );
            }
        }
        return c.Page(items);
    }
}
