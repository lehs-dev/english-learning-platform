using System.Text.Json;
using System.Security.Cryptography;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Application.Retention;
using EStudy.Domain.Common;
using EStudy.Domain.Engagement;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.AcademicDemo.AcademicCatalog;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicStudy(StudyDbContext db, AcademicCatalog catalog, ICurriculumQueries curricula,
    AcademicVocabulary vocabulary, ReviewUseCases reviews,
    IStudyPreferenceCommit studyPreferences, AcademicMaterials materials, TimeProvider clock)
{
    private static readonly TimeSpan DemoOffset = TimeSpan.FromHours(7);
    private static readonly string[] Levels = ["A1", "A2", "B1", "B2", "C1", "C2"];
    private static readonly string[] Certificates = ["IELTS", "TOEIC", "Chưa rõ / Chỉ muốn học"];

    public sealed record Preferences(string? Name, string Level, string TargetLevel, string Goal, string Certificate,
        string Accent, int Minutes, bool Privacy, bool Onboarded, Guid? Revision = null);
    public sealed record WordSet(string Id, string Name, string[] Words);
    public sealed record BankInput(string[]? Saved, WordSet[]? CustomSets, string[]? DictionaryHistory);
    public sealed record StartInput(string ActivityId, string Mode, string? Intent, bool? Resume, Guid? RetrySessionId,
        string[]? WordIds);
    public sealed record SessionInput(string Action, string? ItemId, string? Value, bool Skip, int? Index,
        Guid? ExpectedRevision = null, Guid? RequestKey = null);
    internal sealed record CardSchedule(int Stage, DateTimeOffset DueAt);
    internal sealed record Profile(Preferences Preferences)
    {
        public Dictionary<string, CardSchedule> Bank { get; set; } = [];
        public bool BankMigrated { get; set; }
        public WordSet[] Sets { get; set; } = [];
        public string[] DictionaryHistory { get; set; } = [];
        public DateOnly[] CheckIns { get; set; } = [];
    }

    private sealed record CompletionFact(string CompletionKey, string Module, DateTimeOffset StartedAt, DateTimeOffset CompletedAt,
        long PausedMilliseconds);
    private sealed record HistoryItem(Guid Id, string Title, string? CourseTitle, string Module, DateTimeOffset CompletedAt,
        long DurationSeconds, decimal? Percent, string? Mode = null, bool IsRetry = false);
    private sealed record Answer(string Value, bool? Correct, int? Earned, bool Assisted, bool Skipped, DateTimeOffset AnsweredAt);
    private sealed record Result(int Answered, int TotalItems, int? Earned, int? Total, int? Percent, int Assisted, string[] MissedIds);
    private sealed record State(Guid Id, Activity Activity, string Intent, DateTimeOffset StartedAt)
    {
        public int Index { get; set; }
        public string Status { get; set; } = "InProgress";
        public Dictionary<string, Answer> Answers { get; init; } = [];
        public Dictionary<string, string> Drafts { get; init; } = [];
        public Dictionary<string, bool> Hints { get; init; } = [];
        public DateTimeOffset? CompletedAt { get; set; }
        public DateTimeOffset? PausedAt { get; set; }
        public long PausedMilliseconds { get; set; }
        public bool IsRetry { get; set; }
        public Guid Revision { get; set; }
        public Guid? LastRequestKey { get; set; }
        public string? LastRequestFingerprint { get; set; }
    }

    public async Task<object> DashboardAsync(Guid learner, CancellationToken ct)
    {
        var (_, profile) = await LoadAsync(learner, ct);
        var words = await vocabulary.WordsAsync(ct);
        var savedBank = await SavedBankAsync(learner, words, ct);
        var learning = await db.LearningProfiles.AsNoTracking().SingleOrDefaultAsync(row => row.UserId == learner, ct);
        var avatarRevision = await db.Set<AcademicLearnerAvatar>().AsNoTracking().Where(row => row.LearnerId == learner)
            .Select(row => (Guid?)row.Revision).SingleOrDefaultAsync(ct);
        var preferences = DashboardPreferences(profile.Preferences, learning);
        var data = await db.Set<AcademicSession>().FromSqlInterpolated($"""
            SELECT * FROM [academic].[Sessions]
            WHERE [LearnerId] = {learner} AND JSON_VALUE([Payload], '$.status') = N'InProgress'
            UNION ALL
            SELECT * FROM (
                SELECT TOP (150) * FROM [academic].[Sessions]
                WHERE [LearnerId] = {learner} AND JSON_VALUE([Payload], '$.status') = N'Completed'
                ORDER BY [UpdatedAt] DESC, [Id]
            ) AS recent
            """).AsNoTracking().OrderByDescending(row => row.UpdatedAt).ThenBy(row => row.Id).ToListAsync(ct);
        var sessions = data.Select(x => Decode<State>(x.Payload)).ToArray();
        var completed = await db.Database.SqlQuery<CompletionFact>($"""
            SELECT JSON_VALUE([Payload], '$.activity.completionKey') AS [CompletionKey],
                JSON_VALUE([Payload], '$.activity.module') AS [Module],
                CONVERT(datetimeoffset, JSON_VALUE([Payload], '$.startedAt')) AS [StartedAt],
                CONVERT(datetimeoffset, JSON_VALUE([Payload], '$.completedAt')) AS [CompletedAt],
                COALESCE(TRY_CONVERT(bigint, JSON_VALUE([Payload], '$.pausedMilliseconds')), CONVERT(bigint, 0)) AS [PausedMilliseconds]
            FROM [academic].[Sessions]
            WHERE [LearnerId] = {learner} AND JSON_VALUE([Payload], '$.status') = N'Completed'
            """).ToListAsync(ct);
        var courseCompletions = from session in db.Sessions.AsNoTracking()
                                join enrollment in db.Enrollments.AsNoTracking()
                                    on new { Id = session.EnrollmentId, session.CourseVersionId }
                                    equals new { enrollment.Id, enrollment.CourseVersionId }
                                where enrollment.UserId == learner && session.Status == SessionStatus.Completed &&
                                    session.CompletedAt != null && session.Completion != null
                                select session;
        var courseTimes = await courseCompletions.Select(session => new
        {
            session.EnrollmentId,
            session.LessonId,
            session.StartedAt,
            CompletedAt = session.CompletedAt!.Value
        }).ToListAsync(ct);
        var history = (await ReadHistoryAsync(learner, 0, 150, true, "", "", "", "", ct)).Select(Summarize).ToArray();
        var moduleStatistics = await ReadModuleStatisticsAsync(learner, ct);
        var now = clock.GetUtcNow();
        var today = Day(now);
        var done = completed.Select(s => s.CompletionKey).ToHashSet(StringComparer.Ordinal);
        var todayDone = completed.Where(s => Day(s.CompletedAt) == today)
            .Select(s => s.CompletionKey).ToHashSet(StringComparer.Ordinal);
        var active = sessions.Where(session => session.Status == "InProgress" && !session.IsRetry)
            .GroupBy(session => session.Activity.CompletionKey, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Min(session => 1m - (decimal)session.Answers.Count / session.Activity.Items.Length),
                StringComparer.Ordinal);
        var lastCourseCompletions = courseTimes.GroupBy(session => (session.EnrollmentId, session.LessonId))
            .ToDictionary(group => group.Key, group => group.Max(session => session.CompletedAt));
        var courseTasks = await CoursePlanAsync(learner, today, lastCourseCompletions, todayDone, active, ct);
        var time = completed.Select(s => (s.CompletedAt, Seconds: DurationSeconds(s.StartedAt, s.CompletedAt, s.PausedMilliseconds)))
            .Concat(courseTimes.Select(s => (s.CompletedAt, Seconds: DurationSeconds(s.StartedAt, s.CompletedAt))))
            .ToLookup(s => Day(s.CompletedAt), s => s.Seconds);
        var activeDays = profile.CheckIns.Concat(time.Select(group => group.Key)).ToHashSet();
        var anchor = activeDays.Contains(today) ? today : today.AddDays(-1);
        var streak = 0;
        while (activeDays.Contains(anchor.AddDays(-streak)))
            streak++;
        var xp = await db.Set<XpLedgerEntry>().Where(x => x.LearnerId == learner).SumAsync(x => (long)x.Delta, ct);
        var available = await materials.ActivitiesAsync(ct);
        return new
        {
            preferences,
            avatarRevision,
            timeZoneId = learning?.TimeZoneId ?? "Asia/Ho_Chi_Minh",
            xp,
            streak,
            day = profile.CheckIns.Contains(today) ? today.ToString("yyyy-MM-dd") : "",
            done,
            saved = savedBank.Select(pair => pair.Word.En),
            savedWords = savedBank.Select(pair => pair.Word),
            srs = savedBank.ToDictionary(pair => pair.Word.En,
                pair => new { pair.Card.Stage, pair.Card.DueAt, due = pair.Card.DueAt.ToOffset(DemoOffset).ToString("dd/MM HH:mm") }),
            customSets = profile.Sets,
            profile.DictionaryHistory,
            dailyPlan = DailyPlan(available, words, preferences.Level, preferences.Minutes, done, todayDone, active, courseTasks),
            todayDone,
            history,
            moduleStatistics,
            calculatedAt = now,
            durationSeconds = time.SelectMany(day => day).Sum(),
            weeklyActivity = Enumerable.Range(0, 7).Select(i => today.AddDays(i - 6)).Select(date => new
            {
                date,
                sessions = time[date].Count(),
                durationSeconds = time[date].Sum(),
                checkedIn = profile.CheckIns.Contains(date)
            }),
            moduleProgress = ModuleProgress(available, done, completed.Where(s => s.Module == "Vocabulary" && s.CompletionKey != "tu-vung/review")
                .Select(s => s.CompletionKey).Distinct(StringComparer.Ordinal).Count()),
            dueWords = savedBank.Count(pair => pair.Card.DueAt <= now),
            curriculum = await CurriculumProgressAsync(learner, now, ct),
            sessions = sessions.Select(Project)
        };
    }

    private async Task<IReadOnlyList<PlanItem>> CoursePlanAsync(Guid learner, DateOnly today,
        IReadOnlyDictionary<(Guid EnrollmentId, Guid LessonId), DateTimeOffset> lastCompletions,
        HashSet<string> todayDone, Dictionary<string, decimal> active, CancellationToken ct)
    {
        const int defaultMinutes = CoursePreview.DefaultLessonMinutes;
        var eligible = from enrollment in db.Enrollments.AsNoTracking()
                       join version in db.CourseVersions.AsNoTracking() on enrollment.CourseVersionId equals version.Id
                       where enrollment.UserId == learner && enrollment.Status != EnrollmentStatus.Withdrawn &&
                           version.Status == PublicationStatus.Published &&
                           !db.Set<CourseVersionAccessBlock>().Any(block => block.CourseVersionId == version.Id)
                       select enrollment;
        var lessons = await (from enrollment in eligible
                             join lesson in db.Set<Lesson>().AsNoTracking() on enrollment.CourseVersionId
                                 equals EF.Property<Guid>(lesson, "CourseVersionId")
                             join section in db.Set<Section>().AsNoTracking() on lesson.SectionId equals section.Id
                             orderby enrollment.EnrolledAt descending, enrollment.Id, section.Position, lesson.Position, lesson.Id
                             select new
                             {
                                 EnrollmentId = enrollment.Id,
                                 enrollment.CourseVersionId,
                                 LessonId = lesson.Id,
                                 lesson.Title
                             })
            .ToListAsync(ct);
        var openSessions = await (from enrollment in eligible
                                  join session in db.Sessions.AsNoTracking()
                                      on new { EnrollmentId = enrollment.Id, enrollment.CourseVersionId }
                                      equals new { session.EnrollmentId, session.CourseVersionId }
                                  where session.EndedAt == null &&
                                      (session.Status == SessionStatus.Active || session.Status == SessionStatus.Paused)
                                  let required = session.Activities.Where(item => item.Required || item.RequiresAcknowledgment)
                                  select new
                                  {
                                      session.Id,
                                      session.EnrollmentId,
                                      session.LessonId,
                                      Total = required.Count(),
                                      Remaining = required.Count(item => item.AcknowledgedAt == null &&
                                          !session.AnswerSubmissions.Any(answer => answer.ExerciseId == item.ExerciseId))
                                  }).ToDictionaryAsync(row => (row.EnrollmentId, row.LessonId), ct);

        var tasks = new List<PlanItem>();
        var suggested = new HashSet<Guid>();
        foreach (var lesson in lessons)
        {
            var path = $"khoa-hoc/{lesson.CourseVersionId:D}/{lesson.LessonId:D}";
            var lessonKey = (lesson.EnrollmentId, lesson.LessonId);
            var taskKey = $"course-lesson:{lesson.EnrollmentId:D}:{lesson.LessonId:D}";
            var hasCompletion = lastCompletions.TryGetValue(lessonKey, out var completedAt);
            if (hasCompletion && Day(completedAt) == today)
                todayDone.Add(taskKey);
            else if (openSessions.TryGetValue(lessonKey, out var open))
            {
                path += $"/{open.Id:D}";
                active[taskKey] = open.Total == 0 ? 1m : (decimal)open.Remaining / open.Total;
            }
            else if (hasCompletion || !suggested.Add(lesson.EnrollmentId))
                continue;
            tasks.Add(new PlanItem("Bài trong khóa học", lesson.Title, path, defaultMinutes, taskKey));
        }
        return tasks;
    }

    public async Task SavePreferencesAsync(Guid learner, Preferences input, CancellationToken ct)
    {
        if (!Levels.Contains(input.Level) || !Levels.Contains(input.TargetLevel) ||
            Array.IndexOf(Levels, input.TargetLevel) < Array.IndexOf(Levels, input.Level) ||
            !Certificates.Contains(input.Certificate) || input.Accent is not ("Anh-Anh" or "Anh-Mỹ") ||
            input.Name?.Trim().Length is not (>= 2 and <= 40) || input.Name.Any(char.IsControl))
            throw Invalid("Lựa chọn hồ sơ chưa hợp lệ.");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockAsync(learner, ct);
        var learning = await db.LearningProfiles.FindAsync([learner], ct);
        if (learning?.Rev != input.Revision)
            throw PreferenceConflict();
        var minutesChanged = learning is not null && learning.DailyMinutes != input.Minutes;
        var (row, state) = await LoadAsync(learner, ct);
        var preferences = input with { Name = input.Name.Trim(), Onboarded = true, Revision = null };
        var level = Enum.Parse<ProficiencyLevel>(preferences.Level);
        var accent = preferences.Accent == "Anh-Anh" ? "UK" : "US";
        var now = clock.GetUtcNow();
        try
        {
            if (learning is null)
                db.LearningProfiles.Add(LearningProfile.Create(learner, level, preferences.Goal, accent,
                    preferences.Minutes, "Asia/Ho_Chi_Minh", "Anonymous", null, Guid.NewGuid(), now));
            else
                learning.ChangePreferences(level, preferences.Goal, accent, preferences.Minutes, learning.TimeZoneId,
                    learning.LeaderboardDisplayMode, learning.LeaderboardDisplayName, Guid.NewGuid(), now);
            var account = await db.AccountStates.FindAsync([learner], ct);
            if (account is not null && account.DisplayName != preferences.Name)
                account.ChangeAcademicDisplayName(preferences.Name, now);
        }
        catch (DomainException)
        {
            throw Invalid("Kiểm tra lại mục tiêu, thời lượng học và thông tin hiển thị.");
        }
        Save(learner, row, state with { Preferences = preferences });
        try
        {
            if (minutesChanged)
                await studyPreferences.CommitAsync(learner, now, ct);
            else
                await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException) { throw PreferenceConflict(); }
        catch (DbUpdateException error) when (learning is null && error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw PreferenceConflict();
        }
        await tx.CommitAsync(ct);
    }

    private static Preferences DashboardPreferences(Preferences saved, LearningProfile? learning)
    {
        if (learning is null)
            return saved;
        var level = learning.Level.ToString();
        var target = Array.IndexOf(Levels, saved.TargetLevel) < Array.IndexOf(Levels, level) ? level : saved.TargetLevel;
        return saved with
        {
            Level = level,
            TargetLevel = target,
            Goal = learning.Goal,
            Minutes = learning.DailyMinutes,
            Accent = learning.Accent switch
            {
                "UK" => "Anh-Anh",
                "US" => "Anh-Mỹ",
                _ => saved.Accent
            },
            Onboarded = true,
            Revision = learning.Rev
        };
    }

    private static UseCaseException PreferenceConflict() =>
        new(409, "profile.concurrent_update", "Hồ sơ đã thay đổi. Hãy tải lại và lưu lần nữa.");

    public async Task CheckInAsync(Guid learner, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockAsync(learner, ct);
        var (row, state) = await LoadAsync(learner, ct);
        RequireOnboarded(state);
        state.CheckIns = state.CheckIns.Append(Day(clock.GetUtcNow())).Distinct()
            .OrderDescending().Take(366).ToArray();
        Save(learner, row, state);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task SaveBankAsync(Guid learner, BankInput input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockAsync(learner, ct);
        var (row, state) = await LoadAsync(learner, ct);
        RequireOnboarded(state);
        var words = await vocabulary.WordsAsync(ct);
        var byTerm = words.ToDictionary(word => word.En, StringComparer.OrdinalIgnoreCase);
        var current = await SavedBankAsync(learner, words, ct);
        var savedIds = current.Select(pair => pair.Word.Id).ToHashSet();
        if (input.Saved is { } saved)
        {
            var selected = BankWords(saved, 100, byTerm).ToArray();
            await UpdateBankAsync(learner, words, selected, clock.GetUtcNow(), ct);
            if (state.Bank.Count == 0)
                state.BankMigrated = true;
            savedIds = selected.Select(word => word.Id).ToHashSet();
            state.Sets = state.Sets.Select(set => set with
            {
                Words = set.Words.Where(term => byTerm.TryGetValue(term, out var word) && savedIds.Contains(word.Id)).ToArray()
            }).ToArray();
        }
        if (input.CustomSets is { } sets)
        {
            if (sets.Length > 20 || sets.Any(set => set is null || !Guid.TryParse(set.Id, out _) ||
                string.IsNullOrWhiteSpace(set.Name) || set.Name.Trim().Length > 50 || set.Words is null) ||
                sets.Select(set => set.Id).Distinct().Count() != sets.Length ||
                sets.Select(set => SearchKey(set.Name)).Distinct().Count() != sets.Length)
                throw Invalid("Bộ từ cần tên riêng từ 1 đến 50 ký tự.");
            state.Sets = sets.Select(set => new WordSet(set.Id, set.Name.Trim(), BankWords(set.Words, 100, byTerm)
                .Where(word => savedIds.Contains(word.Id)).Select(word => word.En).ToArray())).ToArray();
        }
        if (input.DictionaryHistory is { } history)
            state.DictionaryHistory = BankWords(history, 20, byTerm).Select(word => word.En).ToArray();
        Save(learner, row, state);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException) { throw BankConflict(); }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 } sql &&
            sql.Message.Contains("UX_LearnerVocabulary_UserId_EntryId", StringComparison.Ordinal))
        {
            throw BankConflict();
        }
        await tx.CommitAsync(ct);
    }

    public async Task<object> StartAsync(Guid learner, StartInput input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.ActivityId) || input.ActivityId.Length > 240 ||
            input.Intent is not (null or "Study" or "Practice" or "Test"))
            throw Invalid("Phiên học chưa hợp lệ.");
        var intent = input.Intent ?? "Study";
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockAsync(learner, ct);
        var (_, profile) = await LoadAsync(learner, ct);
        RequireOnboarded(profile);
        var now = clock.GetUtcNow();
        Activity activity;
        if (input.RetrySessionId is { } retry)
        {
            var sourceRow = await db.Set<AcademicSession>().AsNoTracking().SingleOrDefaultAsync(row =>
                row.Id == retry && row.LearnerId == learner, ct) ?? throw Missing();
            var source = Decode<State>(sourceRow.Payload);
            var missed = Grade(source).MissedIds;
            if (source.Status != "Completed" || missed.Length == 0)
                throw Invalid("Phiên chưa có câu sai để ôn.");
            activity = source.Activity with
            {
                Id = source.Activity.Id + ":retry:" + retry.ToString("N"),
                Items = source.Activity.Items.Where(i => missed.Contains(i.Id)).ToArray()
            };
            intent = "Practice";
        }
        else
        {
            if (input.Resume != false)
            {
                var resumed = await db.Set<AcademicSession>().FromSqlInterpolated($"""
                    SELECT * FROM [academic].[Sessions] WHERE [LearnerId] = {learner}
                        AND JSON_VALUE([Payload], '$.status') = N'InProgress'
                        AND JSON_VALUE([Payload], '$.activity.id') COLLATE Latin1_General_100_BIN2 = {input.ActivityId}
                        AND JSON_VALUE([Payload], '$.activity.mode') COLLATE Latin1_General_100_BIN2 = {input.Mode}
                        AND JSON_VALUE([Payload], '$.intent') = {intent}
                    """).AsNoTracking().OrderByDescending(row => row.UpdatedAt).ThenBy(row => row.Id).FirstOrDefaultAsync(ct);
                if (resumed is not null)
                    return Project(Decode<State>(resumed.Payload));
            }
            activity = input.ActivityId.StartsWith(CurriculumVocabularyPrefix, StringComparison.Ordinal)
                ? await CurriculumVocabularyActivityAsync(learner, input, ct)
                : input.ActivityId.StartsWith("tu-vung/", StringComparison.Ordinal)
                ? await VocabularyActivityAsync(learner, input, now, ct)
                : await materials.FindActivityAsync(input.ActivityId, input.Mode, ct) ?? throw Missing();
        }
        if (intent == "Test" && (activity.Mode == "copy" || activity.Items.All(item => item.Type is "confirm" or "rating")))
            throw Invalid("Chế độ kiểm tra chỉ dành cho hoạt động có thể chấm điểm.");
        var state = new State(Guid.NewGuid(), activity, intent, now)
        {
            IsRetry = input.RetrySessionId.HasValue,
            Revision = Guid.NewGuid()
        };
        db.Set<AcademicSession>().Add(new()
        {
            Id = state.Id,
            LearnerId = learner,
            UpdatedAt = now,
            Payload = Encode(state)
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Project(state);
    }

    public async Task<object> UpdateAsync(Guid learner, Guid id, SessionInput input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockAsync(learner, ct);
        var row = await db.Set<AcademicSession>().SingleOrDefaultAsync(x => x.Id == id && x.LearnerId == learner, ct)
            ?? throw Missing();
        var state = Decode<State>(row.Payload);
        if (input.ExpectedRevision.HasValue != input.RequestKey.HasValue || input.RequestKey == Guid.Empty)
            throw Invalid("Gửi cùng phiên bản và mã yêu cầu của thao tác.");
        var fingerprint = input.RequestKey.HasValue
            ? Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(input with { RequestKey = null }, Json)))
            : null;
        if (input.RequestKey.HasValue && input.RequestKey == state.LastRequestKey)
        {
            if (!string.Equals(fingerprint, state.LastRequestFingerprint, StringComparison.Ordinal))
                throw new UseCaseException(409, "academic.request_changed", "Mã yêu cầu này đã dùng cho thao tác khác.");
            return new { session = Project(state), changed = false, xpGranted = 0 };
        }
        if (input.ExpectedRevision.HasValue && input.ExpectedRevision != state.Revision)
            throw new UseCaseException(409, "academic.session_changed", "Phiên đã thay đổi ở cửa sổ khác. Hãy tải lại.");
        var now = clock.GetUtcNow();
        if (state.Status != "InProgress")
            return new { session = Project(state), changed = false, xpGranted = 0 };
        var item = state.Activity.Items.SingleOrDefault(x => x.Id == input.ItemId);
        var value = input.Value ?? "";
        if (value.Length > 2000)
            throw Invalid("Đáp án tối đa 2.000 ký tự.");
        // A blur save may arrive after a pause has already pinned the draft.
        if (state.PausedAt.HasValue && input.Action == "draft")
            return new { session = Project(state), changed = false, xpGranted = 0 };
        if (state.PausedAt.HasValue && input.Action is not ("resume" or "pause" or "abandon"))
            throw new UseCaseException(409, "academic.session_paused", "Phiên đã tạm dừng. Hãy tiếp tục trước khi thao tác.");
        int xp = 0;
        switch (input.Action)
        {
            case "pause":
                if (state.PausedAt.HasValue)
                    return new { session = Project(state), changed = false, xpGranted = 0 };
                if (item is not null && !state.Answers.ContainsKey(item.Id) && input.Value is not null)
                    state.Drafts[item.Id] = value;
                state.PausedAt = now;
                break;
            case "resume":
                if (state.PausedAt is not { } pausedAt)
                    return new { session = Project(state), changed = false, xpGranted = 0 };
                if (now > pausedAt)
                    state.PausedMilliseconds += (long)(now - pausedAt).TotalMilliseconds;
                state.PausedAt = null;
                break;
            case "draft" when item is not null:
                if (state.Answers.ContainsKey(item.Id))
                    return new { session = Project(state), changed = false, xpGranted = 0 };
                state.Drafts[item.Id] = value;
                break;
            case "hint" when item is { Type: "text" } && !state.Answers.ContainsKey(item.Id) && state.Intent != "Test":
                state.Hints[item.Id] = true;
                break;
            case "answer-next" when item is not null && state.Intent == "Test":
            case "answer" when item is not null:
                if (state.Answers.TryGetValue(item.Id, out var accepted))
                {
                    if (input.Action == "answer-next" && (accepted.Value != (input.Skip ? "" : value) || accepted.Skipped != input.Skip))
                        throw new UseCaseException(409, "academic.answer_changed", "Câu này đã được ghi nhận. Hãy tải lại phiên học.");
                    return new { session = Project(state), changed = false, xpGranted = 0 };
                }
                if (input.Action == "answer-next" && item.Id != state.Activity.Items[state.Index].Id)
                    throw new UseCaseException(409, "academic.cursor_changed", "Vị trí phiên học đã thay đổi. Hãy tải lại.");
                if (item.Type == "rating")
                {
                    if (input.Skip || !Enum.GetNames<RecallRating>().Contains(value))
                        throw Invalid("Chọn một mức độ nhớ hợp lệ.");
                    xp = await RateAsync(learner, state.Id, item, Enum.Parse<RecallRating>(value), now, ct);
                }
                state.Answers[item.Id] = Evaluate(item, value, input.Skip, state.Hints.ContainsKey(item.Id), now);
                state.Drafts.Remove(item.Id);
                if (input.Action == "answer-next")
                {
                    var next = Array.FindIndex(state.Activity.Items, state.Index + 1, i => !state.Answers.ContainsKey(i.Id));
                    if (next == -1)
                        next = Array.FindIndex(state.Activity.Items, i => !state.Answers.ContainsKey(i.Id));
                    if (next != -1)
                        state.Index = next;
                    else
                        xp = await FinishAsync(learner, state, now, ct);
                }
                break;
            case "move" when input.Index is >= 0 && input.Index < state.Activity.Items.Length:
                state.Index = input.Index.Value;
                break;
            case "abandon":
                state.Status = "Abandoned";
                break;
            case "finish" when state.Answers.Count == state.Activity.Items.Length:
                xp = await FinishAsync(learner, state, now, ct);
                break;
            default:
                throw Invalid("Thao tác không hợp lệ cho phiên này.");
        }
        state.Revision = Guid.NewGuid();
        state.LastRequestKey = input.RequestKey;
        state.LastRequestFingerprint = fingerprint;
        row.Payload = Encode(state);
        row.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new { session = Project(state), changed = true, xpGranted = xp };
    }

    private Task<int> FinishAsync(Guid learner, State state, DateTimeOffset now, CancellationToken ct)
    {
        state.CompletedAt = now;
        state.Status = "Completed";
        return GrantCompletionXpAsync(learner, state, now, ct);
    }

    private async Task<int> GrantCompletionXpAsync(Guid learner, State state, DateTimeOffset now, CancellationToken ct)
    {
        if (state.IsRetry || state.Activity.Mode == "review" ||
            state.Activity.CompletionKey.StartsWith("tu-vung/set-", StringComparison.Ordinal))
            return 0;
        var grant = XpGrant.SelfStudyCompleted(state.Activity.CompletionKey);
        if (await db.Set<XpLedgerEntry>().AnyAsync(x => x.LearnerId == learner && x.SourceKey == grant.SourceKey, ct))
            return 0;
        db.Set<XpLedgerEntry>().Add(new(learner, grant, state.Id, now));
        return grant.Delta;
    }

    private async Task<Activity> VocabularyActivityAsync(Guid learner, StartInput input, DateTimeOffset now, CancellationToken ct)
    {
        var template = catalog.Find("tu-vung", input.Mode) ?? throw Missing();
        if (input.WordIds is not { Length: > 0 and <= 100 })
            throw Missing();
        var requested = input.WordIds.ToHashSet();
        var words = await vocabulary.WordsAsync(ct);
        var byId = words.ToDictionary(word => word.Id);
        if (requested.Any(string.IsNullOrWhiteSpace) || !requested.All(byId.ContainsKey))
            throw Invalid("Có từ không thuộc kho học liệu.");
        var source = input.ActivityId.Split('/')[1];
        var (_, state) = await LoadAsync(learner, ct);
        var savedBank = source is "review" or "saved" ? await SavedBankAsync(learner, words, ct) : [];
        IEnumerable<string> allowed = source switch
        {
            "review" when input.Mode == "review" => savedBank.Where(pair => pair.Card.DueAt <= now).Select(pair => pair.Word.Id),
            _ when input.Mode == "review" => [],
            "saved" => savedBank.Select(pair => pair.Word.Id),
            _ when source.StartsWith("set-", StringComparison.Ordinal) =>
                words.Where(word => state.Sets.Any(set => "set-" + set.Id == source && set.Words.Contains(word.En))).Select(word => word.Id),
            _ when source.Length > 0 => AcademicVocabulary.InBank(words, source).Select(word => word.Id),
            _ => [],
        };
        var ids = allowed.ToHashSet();
        if (!requested.IsSubsetOf(ids))
            throw Invalid("Danh sách từ đã thay đổi. Hãy tải lại và chọn bài ôn.");
        var authoredItems = template.Items.Where(item => requested.Contains(item.Id) &&
            catalog.Words.TryGetValue(item.Id, out var original) && byId[item.Id] is var current &&
            current.Vi == original.Vi && current.Ipa == original.Ipa && current.Example == original.Example && current.Trans == original.Trans).ToArray();
        var authoredIds = authoredItems.Select(item => item.Id).ToHashSet();
        var items = authoredItems.Concat(words.Where(word => requested.Contains(word.Id) && !authoredIds.Contains(word.Id))
            .Select(word => AcademicVocabulary.PracticeItem(word, words, input.Mode))).ToArray();
        return template with { Id = input.ActivityId, CompletionKey = StudyKey(input.ActivityId), Items = items };
    }

    private async Task<int> RateAsync(Guid learner, Guid sessionId, Item item, RecallRating rating,
        DateTimeOffset now, CancellationToken ct)
    {
        var card = await materials.ReviewEntryIdAsync(item.Id, ct) is Guid entryId ? await db.Set<LearnerVocabulary>().AsNoTracking().SingleOrDefaultAsync(
            saved => saved.UserId == learner && saved.EntryId == entryId && !saved.IsSuspended, ct) : null;
        if (card is null)
            throw Invalid("Từ này đã được bỏ lưu.");
        if (card.DueAt > now)
            throw Invalid("Từ này đã được ôn. Hãy cập nhật danh sách đến hạn.");
        var requestKey = ReviewRequestKey(sessionId, item.Id);
        var result = await reviews.ReviewAsync(new Actor(learner, new HashSet<string>()), card.Id,
            new(rating.ToString(), requestKey, card.Revision), ct);
        return XpGrant.Review(result.Id, result.PreviousDueAt, result.ReviewedAt, rating)?.Delta ?? 0;
    }

    private static string ReviewRequestKey(Guid sessionId, string itemId) =>
        AcademicBootstrap.Stable($"review:{sessionId:D}:{itemId}").ToString("N");

    private static Answer Evaluate(Item item, string value, bool skip, bool assisted, DateTimeOffset now)
    {
        if (item.Type is "confirm" or "rating")
        {
            if (skip || (item.Type == "confirm" && value != "confirmed"))
                throw Invalid("Cần xác nhận trước khi tiếp tục.");
            return new(value, null, null, false, false, now);
        }
        if (!skip && string.IsNullOrWhiteSpace(value))
            throw Invalid("Hãy nhập hoặc chọn đáp án.");
        if (!skip && item.Type == "choice" && item.Options?.Contains(value) != true)
            throw Invalid("Đáp án không nằm trong các lựa chọn.");
        var correct = !skip && (item.Type == "choice" ? value == item.Correct :
            item.Accepted?.Any(expected => ExerciseEvaluator.NormalizeTypingAnswer(expected) == ExerciseEvaluator.NormalizeTypingAnswer(value)) == true);
        return new(skip ? "" : value, correct, correct && !assisted ? 1 : 0, assisted, skip, now);
    }

    private static Result Grade(State state)
    {
        var scored = state.Activity.Items.Where(item => item.Type is "text" or "choice").ToArray();
        var earned = scored.Sum(item => state.Answers.GetValueOrDefault(item.Id)?.Earned ?? 0);
        return new(state.Answers.Count, state.Activity.Items.Length, scored.Length == 0 ? null : earned,
            scored.Length == 0 ? null : scored.Length, scored.Length == 0 ? null :
                (int)Math.Round(100.0 * earned / scored.Length, MidpointRounding.AwayFromZero),
            state.Answers.Values.Count(a => a.Assisted),
            scored.Where(item => state.Answers.TryGetValue(item.Id, out var answer) && answer.Earned != 1)
                .Select(item => item.Id).ToArray());
    }

    private static object Project(State s)
    {
        var completed = s.Status == "Completed";
        var showFeedback = completed || s.Intent != "Test";
        return new
        {
            s.Id,
            activityId = s.Activity.Id,
            s.Activity.CompletionKey,
            s.Activity.Module,
            s.Activity.Mode,
            s.Activity.Title,
            s.Activity.Level,
            s.Intent,
            s.Index,
            s.Status,
            s.StartedAt,
            s.CompletedAt,
            s.IsRetry,
            s.PausedAt,
            s.Revision,
            durationSeconds = s.CompletedAt is { } end ? SessionDurationSeconds(s, end) : (long?)null,
            result = showFeedback ? Grade(s) : new Result(s.Answers.Count, s.Activity.Items.Length, null, null, null, 0, []),
            answers = showFeedback ? s.Answers : s.Answers.ToDictionary(pair => pair.Key,
                pair => pair.Value with { Correct = null, Earned = null }),
            s.Drafts,
            s.Hints,
            items = s.Activity.Items.Select(item =>
            {
                var reveal = completed || (showFeedback && (s.Answers.ContainsKey(item.Id) || s.Hints.ContainsKey(item.Id))) ||
                    (item.Visible && s.Intent != "Test");
                return reveal || item.Type is "confirm" or "rating" ? item :
                    item with
                    {
                        Accepted = null,
                        Correct = null,
                        Reference = null,
                        Explanation = null,
                        Translation = null,
                        Audio = s.Activity.Module == "Video" || s.Activity.Mode == "translate" ? null : item.Audio
                    };
            }),
        };
    }

    private static long SessionDurationSeconds(State state, DateTimeOffset end) =>
        DurationSeconds(state.StartedAt, end, state.PausedMilliseconds);

    private static long DurationSeconds(DateTimeOffset start, DateTimeOffset end, long pausedMilliseconds = 0) =>
        Math.Max(0, (long)((end - start).TotalMilliseconds - pausedMilliseconds) / 1000);

    private async Task<(AcademicLearner? Row, Profile Data)> LoadAsync(Guid learner, CancellationToken ct)
    {
        var row = await db.Set<AcademicLearner>().FindAsync([learner], ct);
        Profile state;
        if (row is not null)
            state = Decode<Profile>(row.Payload);
        else
        {
            var name = await db.AccountStates.Where(s => s.UserId == learner).Select(s => s.DisplayName).SingleOrDefaultAsync(ct);
            state = new(new(name ?? "Học viên", "A1", "B1", "Giao tiếp", Certificates[^1], "Anh-Mỹ", 15, false, false));
        }
        if (!state.Preferences.Onboarded && await db.LearningProfiles.AnyAsync(profile => profile.UserId == learner, ct))
            state = state with { Preferences = state.Preferences with { Onboarded = true } };
        return (row, state);
    }

    private void Save(Guid learner, AcademicLearner? row, Profile state)
    {
        var payload = Encode(state);
        if (row is null)
            db.Set<AcademicLearner>().Add(new() { Id = learner, Payload = payload });
        else
            row.Payload = payload;
    }

    private static void RequireOnboarded(Profile profile)
    {
        if (!profile.Preferences.Onboarded)
            throw new UseCaseException(403, "academic.onboarding_required", "Hoàn tất thiết lập học tập trước khi bắt đầu.");
    }

    internal static AcademicLearner NewLearner(Guid id, string name, bool onboarded,
        ProficiencyLevel level = ProficiencyLevel.A1, int minutes = 15) => new()
        {
            Id = id,
            Payload = Encode(new Profile(new(name, level.ToString(), Levels[Math.Max(2, Math.Min((int)level + 1, Levels.Length - 1))],
            "Giao tiếp", Certificates[^1], "Anh-Mỹ", minutes, false, onboarded)))
        };

    private static IEnumerable<Word> BankWords(string[] terms, int max, IReadOnlyDictionary<string, Word> words)
    {
        if (terms.Length > max || terms.Any(term => string.IsNullOrWhiteSpace(term) || !words.ContainsKey(term)))
            throw Invalid("Danh sách từ chưa hợp lệ.");
        return terms.Select(term => words[term]).DistinctBy(word => word.Id);
    }

    private Task LockAsync(Guid id, CancellationToken ct)
    {
        var key = "EStudy:AcademicLearner:" + id.ToString("D");
        return db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {key}, @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 8000;
            IF @result < 0 THROW 51069, 'Academic learner lock unavailable.', 1;
            """, ct);
    }

    private static DateOnly Day(DateTimeOffset value) => DateOnly.FromDateTime(value.ToOffset(DemoOffset).DateTime);
    private static string Encode<T>(T data) => JsonSerializer.Serialize(data, Json);
    private static T Decode<T>(string data) => JsonSerializer.Deserialize<T>(data, Json)!;
    internal static UseCaseException Invalid(string message) => new(400, "academic.invalid", message);
    internal static UseCaseException Missing() => new(404, "academic.not_found", "Không tìm thấy nội dung hoặc phiên học.");
}
