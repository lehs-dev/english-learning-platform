using EStudy.Application.Content.Authoring;
using EStudy.Domain.Content;
using EStudy.Domain.Media;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Content.Authoring;

internal sealed class SqlCourseDraftStore(StudyDbContext db) : ICourseDraftStore
{
    public Task<Topic[]> FindTopicsAsync(Guid[] ids, CancellationToken ct) =>
        db.Topics.Where(topic => ids.Contains(topic.Id)).ToArrayAsync(ct);

    public void RemoveCourse(CourseVersion course)
    {
        db.RemoveRange(
            course
                .Lessons.SelectMany(lesson => lesson.Blocks)
                .Select(block => block.Video)
                .OfType<VideoAttachment>()
        );
        db.RemoveRange(course.Contributors);
        db.RemoveRange(course.Lessons);
        db.Remove(course);
    }

    public void RemoveLesson(Lesson lesson)
    {
        db.RemoveRange(
            lesson.Blocks.Select(block => block.Video).OfType<VideoAttachment>()
        );
        db.Remove(lesson);
    }

    public void RemoveSection(Section section) => db.Remove(section);

    public void RemoveExerciseBlock(ContentBlock block) => db.Remove(block);

    public void RemoveInstructionBlock(ContentBlock block)
    {
        if (block.Video is { } video)
            db.Remove(video);
        db.Remove(block);
    }

    public async Task<bool> TryCommitAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
