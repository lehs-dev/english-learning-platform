using EStudy.Domain.Catalog;
using EStudy.Domain.Engagement.Planning;

namespace EStudy.Application.Engagement.Planning;

public interface IPlanningStore
{
    Task<PlanningSettings> SettingsAsync(CancellationToken ct);
    Task SetAsync(short[] minutes, byte[] stamp, CancellationToken ct);
    Task<IReadOnlyList<PeriodRank>> RanksAsync(
        Guid learner,
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    );
    Task<ILookup<long, byte>> RemainingLevelsAsync(
        Guid learner,
        CancellationToken ct
    );
    Task<IReadOnlyList<PlannedLesson>> RemainingAsync(
        Guid learner,
        long path,
        byte start,
        byte target,
        CancellationToken ct
    );
    Task<IReadOnlyList<LearningPathVersion>> PublishedAsync(
        CancellationToken ct
    );
    Task<LearningDay?> LastDayAsync(Guid learner, CancellationToken ct);
    Task<StudyPlan?> ActiveAsync(Guid learner, CancellationToken ct);
    Task<StudyPlan?> EffectiveAsync(
        Guid learner,
        DateOnly day,
        CancellationToken ct
    );
    Task<Guid?> PathKeyAsync(long id, CancellationToken ct);
    Task<LearningPathVersion?> PathAsync(long id, CancellationToken ct);
    Task<IReadOnlyList<PlannedLesson>> LessonsAsync(
        long pathId,
        CancellationToken ct
    );
    Task<IReadOnlyList<StudyTask>> FutureAsync(
        long planId,
        DateOnly date,
        CancellationToken ct
    );
    Task<IReadOnlyList<StudyTask>> TasksAsync(
        Guid learner,
        DateOnly date,
        CancellationToken ct
    );
    Task<StudyTask?> PendingTaskAsync(
        Guid learner,
        long lessonId,
        long? taskId,
        DateOnly? today,
        CancellationToken ct
    );
    Task<IReadOnlyList<TaskProgress>> ProgressAsync(
        Guid learner,
        long? planId,
        CancellationToken ct
    );
    Task<int> StreakAsync(Guid learner, DateOnly through, CancellationToken ct);
    Task<bool> HasPendingAsync(long planId, CancellationToken ct);
    void Add(LearningDay day);
    void Add(StudyPlan plan);
    void Add(IEnumerable<StudyTask> tasks);
}
