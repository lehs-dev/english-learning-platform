using EStudy.Application.Classroom;
using EStudy.Domain.Classroom;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Classroom;

internal sealed class EnrollmentQueries(PlatformDbContext db)
    : IEnrollmentQueries
{
    public async Task<AccessPolicy> PolicyAsync(
        long id,
        CancellationToken ct
    ) =>
        await db
            .Database.SqlQuery<AccessPolicy>(
                $"SELECT JoinMode,Hash FROM classroom.Policies WHERE ClassId={id}"
            )
            .SingleOrDefaultAsync(ct)
        ?? new("Direct", null);

    public Task SetPolicyAsync(
        long id,
        string mode,
        byte[]? hash,
        CancellationToken ct
    ) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE classroom.Policies WHERE ClassId={id}; INSERT classroom.Policies(ClassId,JoinMode,Hash) VALUES({id},{mode},CONVERT(binary(32),{hash})); UPDATE classroom.Classes SET Title=Title WHERE Id={id}",
            ct
        );

    public Task<List<Admission>> AdmissionsAsync(
        Guid? learner,
        long? id,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<Admission>(
                $"SELECT Id,ClassId,LearnerId,State,RequestedAt,JoinedAt,EndedAt,Stamp FROM classroom.Admissions WHERE ({learner} IS NULL OR LearnerId={learner}) AND ({id} IS NULL OR ClassId={id}) ORDER BY Id DESC"
            )
            .ToListAsync(ct);

    public async Task<Admission> RecordAsync(
        long id,
        Guid learner,
        string state,
        DateTime now,
        bool replace,
        CancellationToken ct
    )
    {
        if (replace)
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
DECLARE @since datetime2(3) = (SELECT ProgressSince FROM classroom.Admissions WHERE ClassId={id} AND LearnerId={learner} AND State='Readmitted');
DELETE classroom.Admissions WHERE ClassId={id} AND LearnerId={learner};
INSERT classroom.Admissions(ClassId,LearnerId,State,RequestedAt,ProgressSince,JoinedAt)
VALUES({id},{learner},{state},{now},COALESCE(@since,{now}),CASE WHEN {state}='Active' THEN {now} END);
""",
                ct
            );
        else
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
UPDATE classroom.Admissions SET State={state},JoinedAt=CASE WHEN {state}='Active' THEN {now} ELSE JoinedAt END,EndedAt=CASE WHEN {state}='Active' THEN NULL ELSE {now} END WHERE ClassId={id} AND LearnerId={learner};

""",
                ct
            );
        if (state == "Left" || state == "Removed")
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE study.Attempts SET State='Abandoned',EndReason='Restart',EndedAt={now},UpdatedAt={now} WHERE LearnerId={learner} AND ClassId={id} AND EndedAt IS NULL",
                ct
            );
        return (await AdmissionsAsync(learner, id, ct)).Single();
    }

    public Task<List<TeachingClass>> OwnedAsync(
        Guid actor,
        CancellationToken ct
    ) =>
        db.Set<TeachingClass>()
            .AsNoTracking()
            .Where(x => x.TeacherId == actor)
            .OrderByDescending(x => x.Id)
            .ToListAsync(ct);

    public Task<List<ClassReview>> ReviewsAsync(CancellationToken ct) =>
        db.Set<ClassReview>()
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .ToListAsync(ct);

    public Task<List<ClassSection>> SectionsAsync(
        long id,
        CancellationToken ct
    ) =>
        db.Set<ClassSection>()
            .AsNoTracking()
            .Where(x => x.ClassId == id)
            .OrderBy(x => x.SortNo)
            .ToListAsync(ct);

    public Task<List<long>> QuestionsAsync(long id, CancellationToken ct) =>
        db
            .Database.SqlQuery<long>(
                $"SELECT q.CommentId AS [Value] FROM classroom.Questions q JOIN classroom.Comments c ON c.Id=q.CommentId WHERE c.ClassId={id}"
            )
            .ToListAsync(ct);

    public Task MarkAsync(long id, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT classroom.Questions VALUES({id})",
            ct
        );

    public Task<List<ClassActivity>> ActivityAsync(
        Guid learner,
        long id,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<ClassActivity>(
                $"""
SELECT a.LessonId,a.Id,a.VersionId,a.UpdatedAt,CASE WHEN a.State='Completed' THEN a.EndedAt END CompletedAt,a.CursorNo
FROM study.Attempts a JOIN classroom.Admissions e ON e.ClassId=a.ClassId AND e.LearnerId=a.LearnerId
WHERE a.LearnerId={learner} AND a.ClassId={id} AND e.State='Active' AND a.StartedAt>=e.ProgressSince AND a.State<>'Abandoned' ORDER BY a.UpdatedAt DESC,a.Id DESC
"""
            )
            .ToListAsync(ct);

    public Task<long?> AttemptEnrollmentAsync(
        Guid learner,
        long attempt,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<long?>(
                $"SELECT e.Id AS [Value] FROM study.Attempts a JOIN classroom.Admissions e ON e.ClassId=a.ClassId AND e.LearnerId=a.LearnerId WHERE a.LearnerId={learner} AND a.Id={attempt} AND e.State='Active' AND a.StartedAt>=e.RequestedAt"
            )
            .SingleOrDefaultAsync(ct);
}
