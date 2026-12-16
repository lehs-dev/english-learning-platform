using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Domain.Content;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace EStudy.Infrastructure.Persistence;

internal sealed class CourseOrderCommit(StudyDbContext db) : ICourseOrderCommit
{
    public async Task CommitReorderAsync(Guid versionId, CancellationToken ct)
    {
        // Stage every row in a disjoint positive range (the CHECK constraints
        // forbid negative positions). EF must restore even unchanged positions.
        await using var tx = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(ct)
            : null;
        if (tx is null)
            await GovernanceSecurityTransaction.RequireHeldAsync(db, ct);
        try
        {
            var course = db
                .ChangeTracker.Entries<CourseVersion>()
                .Single(e => e.Entity.Id == versionId);
            var revision = course.Property(c => c.Revision).OriginalValue;
            // Acquire the root write lock and check the original revision before
            // touching children. A concurrent reorder must not stage stale rows.
            var matched = await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE content.CourseVersions SET Revision = Revision WHERE Id = {versionId} AND Revision = {revision}",
                ct
            );
            if (matched != 1)
                throw new UseCaseException(
                    409,
                    "content.concurrent_update",
                    "Refresh the course and retry."
                );

            var sections = db
                .ChangeTracker.Entries<Section>()
                .Where(e =>
                    e.Property<Guid>("CourseVersionId").CurrentValue
                    == versionId
                )
                .Select(e => e.Property(s => s.Position))
                .ToArray();
            var lessons = db
                .ChangeTracker.Entries<Lesson>()
                .Where(e =>
                    e.Property<Guid>("CourseVersionId").CurrentValue
                    == versionId
                )
                .Select(e => e.Property(l => l.Position))
                .ToArray();
            var lessonIds = course
                .Entity.Lessons.Select(lesson => lesson.Id)
                .ToHashSet();
            var blocks = db
                .ChangeTracker.Entries<ContentBlock>()
                .Where(entry => lessonIds.Contains(entry.Entity.LessonId))
                .Select(entry => entry.Property(block => block.Position))
                .ToArray();
            if (blocks.All(position => !position.IsModified))
                blocks = [];
            var originalMax = sections
                .Select(p => p.OriginalValue)
                .Concat(lessons.Select(p => p.OriginalValue))
                .Concat(blocks.Select(p => p.OriginalValue))
                .DefaultIfEmpty(0)
                .Max();
            var targetMax = sections
                .Select(p => p.CurrentValue)
                .Concat(lessons.Select(p => p.CurrentValue))
                .Concat(blocks.Select(p => p.CurrentValue))
                .DefaultIfEmpty(0)
                .Max();
            var offset = Math.Max(originalMax, targetMax);
            if (originalMax > int.MaxValue - offset)
                throw new UseCaseException(
                    409,
                    "content.reorder_recovery_required",
                    "Existing content positions require recovery before reordering."
                );

            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE content.Sections SET [Position] = [Position] + {offset} WHERE [CourseVersionId] = {versionId}",
                ct
            );
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE content.Lessons SET [Position] = [Position] + {offset} WHERE [CourseVersionId] = {versionId}",
                ct
            );
            if (blocks.Length > 0)
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"""
                    UPDATE block SET [Position] = block.[Position] + {offset}
                    FROM content.ContentBlocks block JOIN content.Lessons lesson ON lesson.Id = block.LessonId
                    WHERE lesson.CourseVersionId = {versionId}
                    """,
                    ct
                );
            // Raw SQL bypassed EF's snapshots. Align the original positions
            // with the staged database values so EF's unique-index dependency
            // graph does not see a circular swap of the old positions.
            ShiftPositions(sections, offset);
            ShiftPositions(lessons, offset);
            ShiftPositions(blocks, offset);
            await db.SaveChangesAsync(ct);
            if (tx is not null)
                await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new UseCaseException(
                409,
                "content.concurrent_update",
                "Refresh the course and retry."
            );
        }
    }

    private static void ShiftPositions<TEntity>(
        IEnumerable<PropertyEntry<TEntity, int>> positions,
        int offset
    )
        where TEntity : class
    {
        foreach (var position in positions)
        {
            position.OriginalValue = checked(position.OriginalValue + offset);
            position.IsModified = true;
        }
    }
}
