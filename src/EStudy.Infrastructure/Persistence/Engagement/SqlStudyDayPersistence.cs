using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlStudyDayPersistence(
    StudyDbContext db,
    IUnitOfWork unitOfWork
) : IStudyDayPersistence
{
    private DbSet<StudyDay> Days => db.Set<StudyDay>();

    public async Task<StudyDayAccount?> ReadAccountAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        var user = await db
            .Users.AsNoTracking()
            .Where(row => row.Id == learnerId)
            .Select(row => new
            {
                row.EmailConfirmed,
                row.LockoutEnabled,
                row.LockoutEnd,
            })
            .SingleOrDefaultAsync(ct);
        if (user is null)
            return null;
        var state = await db
            .AccountStates.AsNoTracking()
            .SingleOrDefaultAsync(row => row.UserId == learnerId, ct);
        return new(
            user.EmailConfirmed,
            user.LockoutEnabled,
            user.LockoutEnd,
            state is not null,
            state?.IsSuspended ?? false,
            state?.ActivationState,
            state?.AccountKind
        );
    }

    public Task<Enrollment?> ReadEnrollmentAsync(
        Guid enrollmentId,
        CancellationToken ct
    ) =>
        db
            .Enrollments.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == enrollmentId, ct);

    public Task<bool> IsVersionBlockedAsync(
        Guid versionId,
        CancellationToken ct
    ) =>
        db.Set<CourseVersionAccessBlock>()
            .AnyAsync(row => row.CourseVersionId == versionId, ct);

    public StudyDay? FindStagedDay(Guid learnerId, DateTimeOffset at) =>
        Days.Local.SingleOrDefault(day =>
            day.LearnerId == learnerId && day.StartUtc <= at && at < day.EndUtc
        );

    public StudyDay? FindStagedPrevious(Guid learnerId, DateTimeOffset at) =>
        Days
            .Local.Where(day => day.LearnerId == learnerId && day.EndUtc <= at)
            .MaxBy(day => day.EndUtc);

    public Task<StudyDay?> FindDayAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    ) =>
        Days.Include(day => day.Intervals)
            .SingleOrDefaultAsync(
                day =>
                    day.LearnerId == learnerId
                    && day.StartUtc <= at
                    && at < day.EndUtc,
                ct
            );

    public Task<StudyDay?> FindPreviousAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    ) =>
        Days.Where(day => day.LearnerId == learnerId && day.EndUtc <= at)
            .OrderByDescending(day => day.EndUtc)
            .FirstOrDefaultAsync(ct);

    public Task<StudyDay?> ReadDayAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    ) =>
        Days.AsNoTracking()
            .SingleOrDefaultAsync(
                day =>
                    day.LearnerId == learnerId
                    && day.StartUtc <= at
                    && at < day.EndUtc,
                ct
            );

    public Task<StudyDay?> ReadPreviousAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    ) =>
        Days.AsNoTracking()
            .Where(day => day.LearnerId == learnerId && day.EndUtc <= at)
            .OrderByDescending(day => day.EndUtc)
            .FirstOrDefaultAsync(ct);

    public Task<StudyDayPreferences> ReadPreferencesAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        db
            .LearningProfiles.AsNoTracking()
            .Where(profile => profile.UserId == learnerId)
            .Select(profile => new StudyDayPreferences(
                profile.TimeZoneId,
                profile.DailyMinutes
            ))
            .SingleAsync(ct);

    public async Task<IReadOnlyList<DateOnly>> ReadQualifiedDatesAsync(
        Guid learnerId,
        DateOnly endDate,
        CancellationToken ct
    ) =>
        await Days.AsNoTracking()
            .Where(day =>
                day.LearnerId == learnerId
                && day.Date <= endDate
                && day.QualifiedAt != null
            )
            .Select(day => day.Date)
            .ToListAsync(ct);

    public void Add(StudyDay day) => Days.Add(day);

    public void AddObservation(SessionStudyObservation observation) =>
        db.Set<SessionStudyObservation>().Add(observation);

    public void AddGrant(
        Guid learnerId,
        XpGrant grant,
        Guid sourceId,
        DateTimeOffset at
    ) => db.Set<XpLedgerEntry>().Add(new(learnerId, grant, sourceId, at));

    public Task SaveAsync(CancellationToken ct) => unitOfWork.CommitAsync(ct);
}
