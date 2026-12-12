using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class TeacherGuidanceStore(
    StudyDbContext db,
    MfaSessionContext session,
    IIdentityAccess identity,
    LearnerOnboarding onboarding,
    EnrollmentUseCases enrollmentUseCases,
    StudyDayStore studyDays,
    CoursePublicationStore publications,
    TimeProvider clock
) : ITeacherGuidance
{
    private const int Size = 20;
    private DbSet<TeacherOffering> Offerings => db.Set<TeacherOffering>();
    private DbSet<LearningRelationship> Relations =>
        db.Set<LearningRelationship>();
    private IQueryable<Guid> OfferingTeachers =>
        TeacherAccessQuery.EligibleTeachers(
            db,
            Permissions.ManageOwnTeacherOffering
        );
    private IQueryable<Guid> RelationshipTeachers =>
        TeacherAccessQuery.EligibleTeachers(
            db,
            Permissions.ManageOwnTeacherRelationships
        );

    // Only active account/epoch relationships occupy seats. The persisted terminal
    // transition is staged by the shared governance epoch writer; epoch checks
    // are an additional fail-closed read barrier.
    private IQueryable<LearningRelationship> Active =>
        Relations
            .AsNoTracking()
            .Where(r =>
                r.EndedAt == null
                && OfferingTeachers.Contains(r.TeacherId)
                && RelationshipTeachers.Contains(r.TeacherId)
                && (
                    db.Set<AccountGovernanceState>()
                        .Where(s => s.UserId == r.TeacherId)
                        .Select(s => (long?)s.AuthorizationEpoch)
                        .FirstOrDefault()
                    ?? 0
                ) == r.TeacherEpochAtActivation
                && (
                    db.Set<AccountGovernanceState>()
                        .Where(s => s.UserId == r.LearnerId)
                        .Select(s => (long?)s.AuthorizationEpoch)
                        .FirstOrDefault()
                    ?? 0
                ) == r.LearnerEpochAtActivation
                && db.AccountStates.Any(s =>
                    s.UserId == r.LearnerId
                    && s.AccountKind == "Learner"
                    && s.ActivationState == "Active"
                    && !s.IsSuspended
                )
                && db.CourseVersions.Any(v =>
                    v.Id == r.CourseVersionId
                    && (
                        v.AuthorId == r.TeacherId
                        || db.Set<TeacherCourseScope>()
                            .Any(s =>
                                s.TeacherId == r.TeacherId
                                && s.CourseId == v.CourseId
                                && s.Guidance
                            )
                    )
                    && !db.CourseVersions.Any(other =>
                        other.CourseId == v.CourseId
                        && other.AuthorId != v.AuthorId
                    )
                    && Offerings.Any(o =>
                        o.Id == r.OfferingId
                        && o.TeacherId == r.TeacherId
                        && o.CourseId == v.CourseId
                    )
                )
            );

    private IQueryable<CourseVersion> CurrentVersions =>
        db
            .CourseVersions.AsNoTracking()
            .Where(v =>
                v.Status == PublicationStatus.Published
                && db.Set<PublicationWindow>()
                    .Any(w =>
                        w.CourseId == v.CourseId
                        && w.CourseVersionId == v.Id
                        && w.EndedAt == null
                    )
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(b => b.CourseVersionId == v.Id)
            );

    private IQueryable<PublicOfferingRow> PublicOffers(
        Guid? profileId = null
    ) =>
        from offering in Offerings.AsNoTracking()
        join profile in TeacherAccessQuery.VisibleProfiles(db)
            on offering.TeacherId equals profile.TeacherId
        join version in CurrentVersions
            on offering.CourseId equals version.CourseId
        where
            offering.IsOpen
            && (!profileId.HasValue || profile.Id == profileId)
            && OfferingTeachers.Contains(offering.TeacherId)
            && RelationshipTeachers.Contains(offering.TeacherId)
            && (
                version.AuthorId == offering.TeacherId
                || db.Set<TeacherCourseScope>()
                    .Any(s =>
                        s.TeacherId == offering.TeacherId
                        && s.CourseId == offering.CourseId
                        && s.Guidance
                    )
            )
            && !db.CourseVersions.Any(v =>
                v.CourseId == offering.CourseId
                && v.AuthorId != version.AuthorId
            )
        select new PublicOfferingRow
        {
            Id = offering.Id,
            ProfileId = profile.Id,
            Title = version.Title,
            Level = version.Level,
            CourseVersionId = version.Id,
            Revision = offering.Revision,
            HasSeat =
                offering.Capacity == null
                || Active.Count(r => r.OfferingId == offering.Id)
                    < offering.Capacity,
        };

    public async Task<GuidedPage<PublicOffering>> PublicOfferingsAsync(
        Guid profileId,
        int page,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        if (
            !await TeacherAccessQuery
                .VisibleProfiles(db)
                .AnyAsync(p => p.Id == profileId, ct)
        )
            throw Missing();
        var query = PublicOffers(profileId);
        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.Title)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * Size)
            .Take(Size)
            .ToArrayAsync(ct);
        await tx.CommitAsync(ct);
        return new(
            items.Select(row => row.ToDto()).ToArray(),
            total,
            page,
            Size
        );
    }

    public async Task<GuidedPage<OfferingView>> OwnOfferingsAsync(
        int page,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await TeacherAsync(
            Permissions.ManageOwnTeacherOffering,
            ct
        );
        var query = Offerings
            .AsNoTracking()
            .Where(o => o.TeacherId == actor.Id);
        var total = await query.CountAsync(ct);
        var items = await Views(
                query
                    .OrderByDescending(o => o.CreatedAt)
                    .ThenBy(o => o.Id)
                    .Skip((page - 1) * Size)
                    .Take(Size)
            )
            .ToArrayAsync(ct);
        await tx.CommitAsync(ct);
        return new(items, total, page, Size);
    }

    private IQueryable<OfferingView> Views(IQueryable<TeacherOffering> query) =>
        from offering in query
        select new OfferingView(
            offering.Id,
            offering.CourseId,
            db.CourseVersions.Where(v =>
                    v.CourseId == offering.CourseId
                    && (
                        v.AuthorId == offering.TeacherId
                        || db.Set<TeacherCourseScope>()
                            .Any(s =>
                                s.TeacherId == offering.TeacherId
                                && s.CourseId == offering.CourseId
                                && s.Guidance
                            )
                    )
                )
                .OrderByDescending(v => v.Number)
                .Select(v => v.Title)
                .FirstOrDefault()
                ?? "Unavailable",
            db.CourseVersions.Where(v =>
                    v.CourseId == offering.CourseId
                    && (
                        v.AuthorId == offering.TeacherId
                        || db.Set<TeacherCourseScope>()
                            .Any(s =>
                                s.TeacherId == offering.TeacherId
                                && s.CourseId == offering.CourseId
                                && s.Guidance
                            )
                    )
                )
                .OrderByDescending(v => v.Number)
                .Select(v => v.Level.ToString())
                .FirstOrDefault()
                ?? "",
            offering.Revision,
            offering.IsOpen,
            offering.Capacity,
            Active.Count(r => r.OfferingId == offering.Id),
            CurrentVersions
                .Where(v =>
                    v.CourseId == offering.CourseId
                    && (
                        v.AuthorId == offering.TeacherId
                        || db.Set<TeacherCourseScope>()
                            .Any(s =>
                                s.TeacherId == offering.TeacherId
                                && s.CourseId == offering.CourseId
                                && s.Guidance
                            )
                    )
                )
                .Select(v => (Guid?)v.Id)
                .SingleOrDefault()
        );

    public async Task<OfferingView> SaveOfferingAsync(
        Guid? id,
        OfferingInput input,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await TeacherAsync(
            Permissions.ManageOwnTeacherOffering,
            ct
        );
        Expect(actor.Id, input.ExpectedAccountId);
        await publications.AcquireAsync(
            input.CourseId,
            PublicationLock.Shared,
            ct
        );
        if (
            !await db.CourseVersions.AnyAsync(
                v =>
                    v.CourseId == input.CourseId
                    && (
                        v.AuthorId == actor.Id
                        || db.Set<TeacherCourseScope>()
                            .Any(s =>
                                s.TeacherId == actor.Id
                                && s.CourseId == input.CourseId
                                && s.Guidance
                            )
                    )
                    && !db.CourseVersions.Any(other =>
                        other.CourseId == input.CourseId
                        && other.AuthorId != v.AuthorId
                    ),
                ct
            )
        )
            throw Missing();
        if (
            input.Open
            && (
                !await CurrentVersions.AnyAsync(
                    v => v.CourseId == input.CourseId,
                    ct
                )
                || !await TeacherAccessQuery
                    .VisibleProfiles(db)
                    .AnyAsync(p => p.TeacherId == actor.Id, ct)
                || !await RelationshipTeachers.ContainsAsync(actor.Id, ct)
            )
        )
            throw Conflict("guided.offering_unavailable");
        TeacherOffering offering;
        if (id.HasValue)
        {
            offering = await Offerings.SingleOrDefaultAsync(
                o =>
                    o.Id == id
                    && o.TeacherId == actor.Id
                    && o.CourseId == input.CourseId,
                ct
            ) ?? throw Missing();
            Change(() =>
                offering.Change(
                    input.ExpectedRevision!.Value,
                    Guid.NewGuid(),
                    input.Capacity,
                    input.Open
                )
            );
        }
        else
        {
            if (
                await Offerings.AnyAsync(
                    o =>
                        o.TeacherId == actor.Id && o.CourseId == input.CourseId,
                    ct
                )
            )
                throw Conflict();
            offering = new(
                Guid.NewGuid(),
                actor.Id,
                input.CourseId,
                Guid.NewGuid(),
                input.Capacity,
                input.Open,
                clock.GetUtcNow()
            );
            Offerings.Add(offering);
        }
        Audit(
            actor.Id,
            id.HasValue
                ? "teachers.offering.update"
                : "teachers.offering.create",
            "TeacherOffering",
            offering.Id,
            offering.Revision,
            new
            {
                revision = offering.Revision,
                open = offering.IsOpen,
                capacity = offering.Capacity,
            }
        );
        await SaveAsync(ct);
        var view = await Views(
                Offerings.AsNoTracking().Where(o => o.Id == offering.Id)
            )
            .SingleAsync(ct);
        await tx.CommitAsync(ct);
        return view;
    }

    // Transfer is explicitly end first, then new consent. The old Enrollment
    // and its version remain pinned even if a newer version is now public.
    private async Task<LearningRelationship> TransferSourceAsync(
        Guid id,
        Guid learnerId,
        CancellationToken ct
    )
    {
        var previous = await Relations
            .AsNoTracking()
            .SingleOrDefaultAsync(
                r => r.Id == id && r.LearnerId == learnerId,
                ct
            )
            ?? throw Missing();
        if (
            previous.EndedAt is null
            || await Relations.AnyAsync(
                r =>
                    r.EnrollmentId == previous.EnrollmentId
                    && r.Id != previous.Id
                    && (r.EndedAt == null || r.ActivatedAt >= previous.EndedAt),
                ct
            )
        )
            throw Conflict("guided.transfer_source_changed");
        if (
            !await db.Enrollments.AnyAsync(
                e =>
                    e.Id == previous.EnrollmentId
                    && e.UserId == learnerId
                    && e.CourseVersionId == previous.CourseVersionId
                    && e.Status != EnrollmentStatus.Withdrawn,
                ct
            )
            || !await db.CourseVersions.AnyAsync(
                v =>
                    v.Id == previous.CourseVersionId
                    && v.Status == PublicationStatus.Published
                    && db.Set<PublicationWindow>()
                        .Any(w => w.CourseVersionId == v.Id)
                    && !db.Set<CourseVersionAccessBlock>()
                        .Any(b => b.CourseVersionId == v.Id),
                ct
            )
        )
            throw Missing();
        return previous;
    }

    public async Task<GuidedPage<TransferChoice>> TransferChoicesAsync(
        Guid relationshipId,
        int page,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await LearnerAsync(ct);
        await studyDays.AcquireAsync(actor.Id, ct);
        var previous = await TransferSourceAsync(relationshipId, actor.Id, ct);
        var pinned = await db
            .CourseVersions.AsNoTracking()
            .SingleAsync(v => v.Id == previous.CourseVersionId, ct);
        await publications.AcquireAsync(
            pinned.CourseId,
            PublicationLock.Shared,
            ct
        );
        previous = await TransferSourceAsync(relationshipId, actor.Id, ct);
        var query =
            from offer in PublicOffers()
            join offering in Offerings.AsNoTracking()
                on offer.Id equals offering.Id
            join profile in TeacherAccessQuery.VisibleProfiles(db)
                on offer.ProfileId equals profile.Id
            join snapshot in db.Set<TeacherProfileSnapshot>()
                on profile.ApprovedSnapshotId equals (Guid?)snapshot.Id
            where
                offering.CourseId == pinned.CourseId
                && offering.TeacherId != previous.TeacherId
                && snapshot.Outcome == TeacherProfileStatus.Approved
            select new
            {
                offer.Id,
                snapshot.DisplayName,
                offer.Revision,
                offer.HasSeat,
            };
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(x => x.DisplayName)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * Size)
            .Take(Size)
            .ToArrayAsync(ct);
        await tx.CommitAsync(ct);
        return new(
            rows.Select(x => new TransferChoice(
                    x.Id,
                    x.DisplayName,
                    pinned.Title,
                    pinned.Id,
                    x.Revision,
                    x.HasSeat
                ))
                .ToArray(),
            total,
            page,
            Size
        );
    }

    public async Task<GuidedJoinReceipt> JoinAsync(
        Guid offeringId,
        GuidedJoinInput input,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await LearnerAsync(ct);
        Expect(actor.Id, input.ExpectedAccountId);
        await studyDays.AcquireAsync(actor.Id, ct);
        var replay = await Relations
            .AsNoTracking()
            .SingleOrDefaultAsync(r => r.JoinRequestId == input.RequestId, ct);
        if (replay is not null)
        {
            if (
                replay.LearnerId != actor.Id
                || replay.OfferingId != offeringId
                || replay.CourseVersionId != input.ExpectedCourseVersionId
                || replay.OfferingRevisionAtJoin
                    != input.ExpectedOfferingRevision
                || replay.SharingPolicyVersion != input.SharingPolicyVersion
                || replay.Alias != input.Alias
                || replay.TransferFromRelationshipId
                    != input.PreviousRelationshipId
                || replay.TransferFromRevision != input.ExpectedPreviousRevision
            )
                throw Conflict("guided.request_conflict");
            await tx.CommitAsync(ct);
            return Receipt(replay);
        }
        var offering = await Offerings
            .AsNoTracking()
            .SingleOrDefaultAsync(o => o.Id == offeringId, ct)
            ?? throw Missing();
        // Shared self-enrollment also uses publication locking. Exclusive here
        // prevents the self/guided insert race without a duplicate Enrollment.
        await publications.AcquireAsync(
            offering.CourseId,
            PublicationLock.Exclusive,
            ct
        );
        var view = await PublicOffers()
            .SingleOrDefaultAsync(x => x.Id == offeringId, ct)
            ?? throw Missing();
        if (
            view.Revision != input.ExpectedOfferingRevision
            || (
                input.PreviousRelationshipId is null
                && view.CourseVersionId != input.ExpectedCourseVersionId
            )
        )
            throw Conflict("guided.stale_offering");
        LearningRelationship? previous = null;
        if (input.PreviousRelationshipId is Guid sourceId)
        {
            previous = await TransferSourceAsync(sourceId, actor.Id, ct);
            if (
                previous.Revision != input.ExpectedPreviousRevision
                || previous.CourseVersionId != input.ExpectedCourseVersionId
            )
                throw Conflict("guided.transfer_source_changed");
            if (
                previous.TeacherId == offering.TeacherId
                || !await db.CourseVersions.AnyAsync(
                    v =>
                        v.Id == previous.CourseVersionId
                        && v.CourseId == offering.CourseId,
                    ct
                )
            )
                throw Missing();
        }
        if (!view.HasSeat)
            throw Conflict("guided.capacity_full");
        var profileName = await (
            from profile in TeacherAccessQuery.VisibleProfiles(db)
            join snapshot in db.Set<TeacherProfileSnapshot>()
                on profile.ApprovedSnapshotId equals (Guid?)snapshot.Id
            where
                profile.TeacherId == offering.TeacherId
                && snapshot.Outcome == TeacherProfileStatus.Approved
            select snapshot.DisplayName
        ).SingleAsync(ct);
        var enrollmentId = previous?.EnrollmentId
            ?? (
                await enrollmentUseCases.EnrollAsync(
                    actor,
                    view.CourseVersionId,
                    ct,
                    actor.Id
                )
            ).Id;
        var enrollment = await db
            .Enrollments.AsNoTracking()
            .SingleAsync(e => e.Id == enrollmentId && e.UserId == actor.Id, ct);
        if (enrollment.Status == EnrollmentStatus.Withdrawn)
            throw Conflict("guided.enrollment_withdrawn");
        var old = await Relations.SingleOrDefaultAsync(
            r => r.EnrollmentId == enrollment.Id && r.EndedAt == null,
            ct
        );
        if (old is not null)
        {
            if (await Active.AnyAsync(r => r.Id == old.Id, ct))
                throw Conflict("guided.relationship_exists");
            old.Revoke(Guid.NewGuid(), clock.GetUtcNow());
            Audit(
                null,
                "teachers.relationship.revoke",
                "LearningRelationship",
                old.Id,
                old.Revision,
                new { reason = "authorization_changed" }
            );
            await SaveAsync(ct);
        }
        var relation = new LearningRelationship(
            Guid.NewGuid(),
            offering,
            enrollment,
            input.ExpectedOfferingRevision,
            input.RequestId,
            input.Alias!,
            profileName,
            await AuthorizationEpochs.ReadAsync(db, offering.TeacherId, ct),
            await AuthorizationEpochs.ReadAsync(db, actor.Id, ct),
            clock.GetUtcNow(),
            previous
        );
        Relations.Add(relation);
        Audit(
            actor.Id,
            previous is null
                ? "teachers.relationship.join"
                : "teachers.relationship.transfer",
            "LearningRelationship",
            relation.Id,
            input.RequestId,
            new
            {
                offeringId,
                enrollmentId = enrollment.Id,
                courseVersionId = enrollment.CourseVersionId,
                policy = relation.SharingPolicyVersion,
                previousRelationshipId = previous?.Id,
                previousRevision = previous?.Revision,
            }
        );
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
        return Receipt(relation);
    }

    private IQueryable<LearningRelationship> ScopedTeacher(Guid teacherId) =>
        Active.Where(r =>
            r.TeacherId == teacherId
            && db.Enrollments.Any(e =>
                e.Id == r.EnrollmentId
                && e.UserId == r.LearnerId
                && e.CourseVersionId == r.CourseVersionId
                && e.Status != EnrollmentStatus.Withdrawn
            )
            && db.CourseVersions.Any(v =>
                v.Id == r.CourseVersionId
                && v.Status == PublicationStatus.Published
                && Offerings.Any(o =>
                    o.Id == r.OfferingId
                    && o.TeacherId == teacherId
                    && o.CourseId == v.CourseId
                )
            )
            && !db.Set<CourseVersionAccessBlock>()
                .Any(b => b.CourseVersionId == r.CourseVersionId)
        );

    public async Task<
        GuidedPage<GuidedRelationshipView>
    > LearnerRelationshipsAsync(int page, CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await LearnerAsync(ct);
        var view = await RelationPageAsync(
            Relations.AsNoTracking().Where(r => r.LearnerId == actor.Id),
            page,
            ct
        );
        await tx.CommitAsync(ct);
        return view;
    }

    public async Task<
        GuidedPage<GuidedRelationshipView>
    > TeacherRelationshipsAsync(int page, CancellationToken ct)
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await TeacherAsync(
            Permissions.ManageOwnTeacherRelationships,
            ct
        );
        var view = await RelationPageAsync(ScopedTeacher(actor.Id), page, ct);
        await tx.CommitAsync(ct);
        return view;
    }

    public async Task<ScopedTeacherProgress> TeacherProgressAsync(
        Guid id,
        int page,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await TeacherAsync(
            Permissions.ReadScopedTeacherProgress,
            ct
        );
        var relation = await ScopedTeacher(actor.Id)
            .SingleOrDefaultAsync(r => r.Id == id, ct)
            ?? throw Missing();
        await studyDays.AcquireAsync(relation.LearnerId, ct);
        var course = await db
            .CourseVersions.AsNoTracking()
            .Where(v => v.Id == relation.CourseVersionId)
            .Select(v => new { v.CourseId, v.Title })
            .SingleAsync(ct);
        await publications.AcquireAsync(
            course.CourseId,
            PublicationLock.Shared,
            ct
        );
        if (
            !await ScopedTeacher(actor.Id)
                .AnyAsync(r => r.Id == relation.Id, ct)
        )
            throw Missing();
        var lessons =
            from lesson in db.Set<Lesson>().AsNoTracking()
            join section in db.Sections.AsNoTracking()
                on lesson.SectionId equals section.Id
            where
                EF.Property<Guid>(lesson, "CourseVersionId")
                == relation.CourseVersionId
            orderby section.Position, lesson.Position, lesson.Id
            select new { lesson.Id, lesson.Title };
        var total = await lessons.CountAsync(ct);
        var rows = await lessons
            .Skip((page - 1) * Size)
            .Take(Size)
            .ToArrayAsync(ct);
        var ids = rows.Select(l => l.Id).ToArray();
        // Never query unscoped Learner summary, goals, SRS or individual answers.
        // Resuming an old self-learning session does not bring it into consent.
        var sessions = db
            .Sessions.AsNoTracking()
            .Where(s =>
                s.EnrollmentId == relation.EnrollmentId
                && s.CourseVersionId == relation.CourseVersionId
                && s.StartedAt >= relation.ActivatedAt
                && ids.Contains(s.LessonId)
            );
        var completion = await sessions
            .Where(s =>
                s.Status == SessionStatus.Completed && s.Completion != null
            )
            .Select(s => new
            {
                s.LessonId,
                s.CompletedAt,
                s.Completion!.Passed,
                s.Completion.ScorePercent,
            })
            .ToArrayAsync(ct);
        var observations = await (
            from observation in db.Set<SessionStudyObservation>().AsNoTracking()
            join session in sessions on observation.SessionId equals session.Id
            where observation.StartUtc >= relation.ActivatedAt
            select new
            {
                session.LessonId,
                observation.StartUtc,
                observation.EndUtc,
                observation.ObservedAt,
            }
        ).ToArrayAsync(ct);
        var results = completion.ToLookup(x => x.LessonId);
        var intervals = observations.ToLookup(x => x.LessonId);
        var items = rows.Select(row =>
            {
                var scores = results[row.Id].ToArray();
                var times = intervals[row.Id].ToArray();
                var graded = scores.Where(s => s.Passed.HasValue).ToArray();
                var last = scores
                    .Select(s => s.CompletedAt)
                    .Concat(times.Select(t => (DateTimeOffset?)t.ObservedAt))
                    .Max();
                return new ScopedLessonProgress(
                    row.Id,
                    row.Title,
                    scores.Length > 0,
                    graded.Length == 0
                        ? null
                        : graded.Any(s => s.Passed == true),
                    scores.Select(s => s.ScorePercent).Max(),
                    last,
                    ScopedStudyTime.Seconds(
                        times.Select(t => (t.StartUtc, t.EndUtc))
                    )
                );
            })
            .ToArray();
        await tx.CommitAsync(ct);
        return new(
            relation.Id,
            relation.Alias,
            course.Title,
            new(items, total, page, Size)
        );
    }

    private async Task<GuidedPage<GuidedRelationshipView>> RelationPageAsync(
        IQueryable<LearningRelationship> query,
        int page,
        CancellationToken ct
    )
    {
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(r => r.ActivatedAt)
            .ThenBy(r => r.Id)
            .Skip((page - 1) * Size)
            .Take(Size)
            .ToArrayAsync(ct);
        return new(await RelationViewsAsync(rows, ct), total, page, Size);
    }

    private async Task<GuidedRelationshipView[]> RelationViewsAsync(
        LearningRelationship[] rows,
        CancellationToken ct
    )
    {
        var versionIds = rows.Select(r => r.CourseVersionId)
            .Distinct()
            .ToArray();
        var ids = rows.Select(r => r.Id).ToArray();
        var versions = await db
            .CourseVersions.AsNoTracking()
            .Where(v => versionIds.Contains(v.Id))
            .Select(v => new { v.Id, v.Title })
            .ToDictionaryAsync(v => v.Id, ct);
        var active = (
            await Active
                .Where(r => ids.Contains(r.Id))
                .Select(r => r.Id)
                .ToArrayAsync(ct)
        ).ToHashSet();
        var lessons = await (
            from lesson in db.Set<Lesson>().AsNoTracking()
            join section in db.Sections.AsNoTracking()
                on lesson.SectionId equals section.Id
            let versionId = EF.Property<Guid>(lesson, "CourseVersionId")
            where
                versionIds.Contains(versionId)
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(b => b.CourseVersionId == versionId)
            orderby section.Position, lesson.Position, lesson.Id
            select new
            {
                versionId,
                lesson.Id,
                lesson.Title,
            }
        ).ToArrayAsync(ct);
        var byVersion = lessons.ToLookup(l => l.versionId);
        return rows.Select(r => new GuidedRelationshipView(
                r.Id,
                r.EnrollmentId,
                r.CourseVersionId,
                versions[r.CourseVersionId].Title,
                r.TeacherDisplayName,
                r.Alias,
                r.SharingPolicyVersion,
                r.ActivatedAt,
                r.Revision,
                r.EndKind ?? (active.Contains(r.Id) ? "Active" : "Revoked"),
                r.EndedAt,
                r.EndReason,
                byVersion[r.CourseVersionId]
                    .Select(l => new GuidedLesson(l.Id, l.Title))
                    .ToArray()
            ))
            .ToArray();
    }

    public async Task<GuidedRelationshipView> EndAsync(
        Guid id,
        GuidedEndInput input,
        bool teacher,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = teacher
            ? await TeacherAsync(Permissions.ManageOwnTeacherRelationships, ct)
            : await LearnerAsync(ct);
        Expect(actor.Id, input.ExpectedAccountId);
        var row = await Relations.SingleOrDefaultAsync(
            r =>
                r.Id == id && (teacher ? r.TeacherId : r.LearnerId) == actor.Id,
            ct
        ) ?? throw Missing();
        await studyDays.AcquireAsync(row.LearnerId, ct);
        if (teacher && !await Active.AnyAsync(r => r.Id == id, ct))
            throw Missing();
        Change(() =>
            row.End(
                input.ExpectedRevision,
                Guid.NewGuid(),
                actor.Id,
                input.Reason,
                clock.GetUtcNow()
            )
        );
        Audit(
            actor.Id,
            "teachers.relationship.end",
            "LearningRelationship",
            row.Id,
            row.Revision,
            new { revision = row.Revision, kind = row.EndKind }
        );
        await SaveAsync(ct);
        var result = (await RelationViewsAsync([row], ct))[0];
        await tx.CommitAsync(ct);
        return result;
    }

    private DbSet<TeacherAssignment> Assignments => db.Set<TeacherAssignment>();

    private async Task<LearningRelationship> AssignmentRelationAsync(
        Guid id,
        Guid actorId,
        bool teacher,
        CancellationToken ct
    )
    {
        var relation = teacher
            ? await TeacherAssignmentQueries
                .Active(db)
                .SingleOrDefaultAsync(
                    r => r.Id == id && r.TeacherId == actorId,
                    ct
                )
            : await Relations
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    r => r.Id == id && r.LearnerId == actorId,
                    ct
                );
        if (relation is null)
            throw Missing();
        await studyDays.AcquireAsync(relation.LearnerId, ct);
        var courseId = await db
            .CourseVersions.Where(v => v.Id == relation.CourseVersionId)
            .Select(v => v.CourseId)
            .SingleAsync(ct);
        await publications.AcquireAsync(courseId, PublicationLock.Shared, ct);
        if (
            teacher
            && !await TeacherAssignmentQueries
                .Active(db)
                .AnyAsync(
                    r => r.Id == relation.Id && r.TeacherId == actorId,
                    ct
                )
        )
            throw Missing();
        return relation;
    }

    public async Task<GuidedPage<AssignmentView>> AssignmentsAsync(
        Guid relationshipId,
        int page,
        bool teacher,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = teacher
            ? await TeacherAsync(Permissions.ManageScopedTeacherAssignments, ct)
            : await LearnerAsync(ct);
        var relation = await AssignmentRelationAsync(
            relationshipId,
            actor.Id,
            teacher,
            ct
        );
        var query = Assignments
            .AsNoTracking()
            .Where(a => a.RelationshipId == relation.Id);
        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(a => a.AssignedAt)
            .ThenBy(a => a.Id)
            .Skip((page - 1) * Size)
            .Take(Size)
            .ToArrayAsync(ct);
        var views = await AssignmentViewsAsync(relation, rows, teacher, ct);
        await tx.CommitAsync(ct);
        return new(views, total, page, Size);
    }

    public async Task<AssignmentView> AssignAsync(
        Guid relationshipId,
        AssignmentInput input,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await TeacherAsync(
            Permissions.ManageScopedTeacherAssignments,
            ct
        );
        Expect(actor.Id, input.ExpectedAccountId);
        var relation = await AssignmentRelationAsync(
            relationshipId,
            actor.Id,
            true,
            ct
        );
        if (relation.Revision != input.ExpectedRelationshipRevision)
            throw Conflict("guided.assignment_conflict");
        if (input.PreviousAssignmentId is Guid previousId)
        {
            var predecessor = await Assignments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    a =>
                        a.Id == previousId
                        && a.RelationshipId == relation.Id
                        && a.LessonId == input.LessonId,
                    ct
                );
            if (
                predecessor is null
                || predecessor.CancelledAt == null
                || predecessor.Revision != input.ExpectedPreviousRevision
            )
                throw Conflict("guided.assignment_conflict");
        }
        var replay = await Assignments
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == input.RequestId, ct);
        if (replay is not null)
        {
            if (
                !replay.MatchesRequest(
                    relation.Id,
                    input.ExpectedRelationshipRevision,
                    input.LessonId,
                    input.Instructions,
                    input.DueAt,
                    input.RequirePass,
                    input.PreviousAssignmentId
                )
            )
                throw Conflict("guided.request_conflict");
            var result = (
                await AssignmentViewsAsync(relation, [replay], true, ct)
            )[0];
            await tx.CommitAsync(ct);
            return result;
        }
        if (
            await Assignments.AnyAsync(
                a =>
                    a.RelationshipId == relation.Id
                    && a.LessonId == input.LessonId
                    && a.PreviousAssignmentId == input.PreviousAssignmentId,
                ct
            )
        )
            throw Conflict("guided.assignment_conflict");
        if (
            !await db.Set<Lesson>()
                .AnyAsync(
                    l =>
                        l.Id == input.LessonId
                        && EF.Property<Guid>(l, "CourseVersionId")
                            == relation.CourseVersionId,
                    ct
                )
        )
            throw Missing();
        var scored = await db.ContentBlocks.AnyAsync(
            b =>
                b.LessonId == input.LessonId
                && b.Type == BlockType.Exercise
                && b.Exercise != null,
            ct
        );
        TeacherAssignment assignment = null!;
        Change(() =>
            assignment = new(
                input.RequestId,
                relation,
                input.ExpectedRelationshipRevision,
                input.LessonId,
                input.Instructions,
                input.DueAt,
                input.RequirePass,
                scored,
                input.PreviousAssignmentId,
                clock.GetUtcNow()
            )
        );
        Assignments.Add(assignment);
        // Durable own in-app notice is the assignment row itself. No external
        // delivery, extra grade/XP or free text in audit.
        Audit(
            actor.Id,
            "teachers.assignment.create",
            "TeacherAssignment",
            assignment.Id,
            assignment.Revision,
            new
            {
                relationshipId,
                lessonId = assignment.LessonId,
                previousAssignmentId = assignment.PreviousAssignmentId,
                requirePass = assignment.RequirePass,
            }
        );
        await SaveAsync(ct);
        var view = (
            await AssignmentViewsAsync(relation, [assignment], true, ct)
        )[0];
        await tx.CommitAsync(ct);
        return view;
    }

    public async Task<AssignmentView> ChangeAssignmentAsync(
        Guid relationshipId,
        Guid assignmentId,
        AssignmentChangeInput input,
        bool feedback,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await TeacherAsync(
            Permissions.ManageScopedTeacherAssignments,
            ct
        );
        Expect(actor.Id, input.ExpectedAccountId);
        var relation = await AssignmentRelationAsync(
            relationshipId,
            actor.Id,
            true,
            ct
        );
        var assignment = await Assignments.SingleOrDefaultAsync(
            a => a.Id == assignmentId && a.RelationshipId == relation.Id,
            ct
        ) ?? throw Missing();
        var completed = await TeacherAssignmentQueries
            .Facts(
                db,
                Assignments.AsNoTracking().Where(a => a.Id == assignment.Id)
            )
            .AnyAsync(ct);
        var now = clock.GetUtcNow();
        if (feedback)
            Change(() =>
                assignment.GiveFeedback(
                    input.ExpectedRevision,
                    Guid.NewGuid(),
                    input.Text,
                    completed,
                    now
                )
            );
        else
            Change(() =>
                assignment.Cancel(
                    input.ExpectedRevision,
                    Guid.NewGuid(),
                    input.Text,
                    completed,
                    now
                )
            );
        Audit(
            actor.Id,
            feedback
                ? "teachers.assignment.feedback"
                : "teachers.assignment.cancel",
            "TeacherAssignment",
            assignment.Id,
            assignment.Revision,
            new { relationshipId, revision = assignment.Revision }
        );
        await SaveAsync(ct);
        var view = (
            await AssignmentViewsAsync(relation, [assignment], true, ct)
        )[0];
        await tx.CommitAsync(ct);
        return view;
    }

    private async Task<AssignmentView[]> AssignmentViewsAsync(
        LearningRelationship relation,
        TeacherAssignment[] rows,
        bool teacher,
        CancellationToken ct
    )
    {
        var ids = rows.Select(a => a.Id).ToArray();
        var lessons = rows.Select(a => a.LessonId).Distinct().ToArray();
        var blocked = await db.Set<CourseVersionAccessBlock>()
            .AnyAsync(b => b.CourseVersionId == relation.CourseVersionId, ct);
        var active = await TeacherAssignmentQueries
            .Active(db)
            .AnyAsync(r => r.Id == relation.Id, ct);
        var titles = blocked
            ? new Dictionary<Guid, string>()
            : await db.Set<Lesson>()
                .AsNoTracking()
                .Where(l =>
                    lessons.Contains(l.Id)
                    && EF.Property<Guid>(l, "CourseVersionId")
                        == relation.CourseVersionId
                )
                .ToDictionaryAsync(l => l.Id, l => l.Title, ct);
        var facts = await TeacherAssignmentQueries
            .Facts(
                db,
                Assignments.AsNoTracking().Where(a => ids.Contains(a.Id))
            )
            .OrderBy(f => f.CompletedAt)
            .ThenBy(f => f.SessionId)
            .ToArrayAsync(ct);
        var byAssignment = facts.ToLookup(f => f.AssignmentId);
        var now = clock.GetUtcNow();
        return rows.Select(a =>
            {
                var fact = byAssignment[a.Id].FirstOrDefault();
                var available = active && a.CancelledAt == null;
                var status =
                    a.CancelledAt.HasValue ? "Cancelled"
                    : fact is not null
                        ? (a.IsLate(fact.CompletedAt) ? "Late" : "Completed")
                    : !available ? "Unavailable"
                    : a.DueAt.HasValue && now > a.DueAt.Value ? "Overdue"
                    : "Pending";
                return new AssignmentView(
                    a.Id,
                    a.RelationshipId,
                    a.LessonId,
                    titles.GetValueOrDefault(a.LessonId, "Unavailable"),
                    a.Instructions,
                    a.AssignedAt,
                    a.DueAt,
                    a.RequirePass,
                    a.Revision,
                    a.PreviousAssignmentId,
                    status,
                    fact?.CompletedAt,
                    teacher ? null : fact?.SessionId,
                    a.CancelledAt,
                    a.CancelReason,
                    a.Feedback,
                    a.FeedbackAt,
                    available
                );
            })
            .ToArray();
    }

    private async Task<Actor> CurrentAsync(CancellationToken ct)
    {
        var ticket = await session.ReadAsync()
            ?? throw GovernanceAuthority.Denied();
        var actor = await identity.GetActorAsync(ticket.UserId, ct)
            ?? throw GovernanceAuthority.Denied();
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || !await db.Users.AnyAsync(
                u => u.Id == ticket.UserId && u.SecurityStamp == ticket.Stamp,
                ct
            )
        )
            throw GovernanceAuthority.Denied();
        return actor;
    }

    private async Task<Actor> LearnerAsync(CancellationToken ct)
    {
        var actor = await CurrentAsync(ct);
        if (
            actor.AccountKind != "Learner"
            || actor.Has(Permissions.AdminAccess)
        )
            throw GovernanceAuthority.Denied();
        await onboarding.RequireCompletedAsync(actor, ct);
        return actor;
    }

    private async Task<Actor> TeacherAsync(
        string permission,
        CancellationToken ct
    )
    {
        var actor = await CurrentAsync(ct);
        if (
            actor.AccountKind != "Teacher"
            || !actor.Has(permission)
            || !await TeacherAccessQuery
                .EligibleTeachers(db, permission)
                .ContainsAsync(actor.Id, ct)
        )
            throw GovernanceAuthority.Denied();
        return actor;
    }

    private static GuidedJoinReceipt Receipt(LearningRelationship r) =>
        new(r.Id, r.EnrollmentId, r.CourseVersionId);

    private void Audit(
        Guid? actor,
        string action,
        string type,
        Guid target,
        Guid revision,
        object details
    ) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actor,
                    action,
                    type,
                    target,
                    clock.GetUtcNow(),
                    revision,
                    details
                )
            );

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw Conflict();
        }
    }

    private static void Change(Action operation)
    {
        try
        {
            operation();
        }
        catch (DomainException ex)
        {
            throw new UseCaseException(
                ex.Code.StartsWith("guided.invalid", StringComparison.Ordinal)
                    ? 400
                    : 409,
                ex.Code,
                ex.Message
            );
        }
    }

    private static void Expect(Guid actual, Guid expected)
    {
        if (actual != expected)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Refresh the current account."
            );
    }

    private static UseCaseException Missing() =>
        new(404, "guided.not_found", "Guided resource unavailable.");

    private static UseCaseException Conflict(string code = "guided.conflict") =>
        new(409, code, "Guided state changed. Refresh and retry.");
}
