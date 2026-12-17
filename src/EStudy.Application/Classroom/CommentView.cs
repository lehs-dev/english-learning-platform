namespace EStudy.Application.Classroom;

public sealed record CommentView(
    long Id,
    long? ParentId,
    Guid AuthorId,
    string? Body,
    string State,
    DateTime CreatedAt,
    byte[] Stamp
);
