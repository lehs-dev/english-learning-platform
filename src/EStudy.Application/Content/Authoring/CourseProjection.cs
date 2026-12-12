using System.Text.Json;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

// The authoring view includes rubrics. Public previews use the separate catalog projection.
public static class CourseProjection
{
    public static CourseDto ToDto(CourseVersion course)
    {
        var sections = course
            .Sections.OrderBy(section => section.Position)
            .Select(ToSection)
            .ToArray();
        var lessons = sections.SelectMany(section => section.Lessons).ToArray();
        var topics = course
            .Topics.OrderBy(topic => topic.Slug)
            .Select(topic => new TopicDto(topic.Slug, topic.Name))
            .ToArray();
        var status = course.ArchivedAt.HasValue
            ? PublicationStatus.Archived
            : course.Status;

        return new CourseDto(
            course.Id,
            course.CourseId,
            course.Title,
            course.Level.ToString(),
            status.ToString(),
            course.Revision,
            course.ReviewNote,
            lessons,
            course.Summary,
            course.Objective,
            topics,
            sections,
            course.Number,
            course.BasedOnVersionId,
            course.PassThresholdOverride,
            course.PriceVnd
        );
    }

    private static SectionDto ToSection(Section section) =>
        new(
            section.Id,
            section.Title,
            section.Objective,
            section.Position,
            section.IsDefault,
            section
                .Lessons.OrderBy(lesson => lesson.Position)
                .Select(ToLesson)
                .ToArray()
        );

    private static LessonDto ToLesson(Lesson lesson) =>
        new(
            lesson.Id,
            lesson.SectionId,
            lesson.Title,
            lesson.Position,
            lesson
                .Blocks.OrderBy(block => block.Position)
                .Select(ToBlock)
                .ToArray(),
            lesson.PassThresholdOverride
        );

    private static ContentBlockDto ToBlock(ContentBlock block)
    {
        var exercise = block.Exercise is { } item
            ? new ExerciseDto(
                item.Id,
                block.SchemaVersion.Split('/')[0],
                item.EvaluatorVersion,
                JsonElement.Parse(item.AnswerJson),
                item.Feedback,
                item.Required,
                item.MaxPoints,
                item.Hint
            )
            : null;
        return new ContentBlockDto(
            block.Id,
            block.Type.ToString(),
            block.Position,
            block.SchemaVersion,
            JsonElement.Parse(block.Payload),
            exercise,
            block.RequiresAcknowledgment
        );
    }
}
