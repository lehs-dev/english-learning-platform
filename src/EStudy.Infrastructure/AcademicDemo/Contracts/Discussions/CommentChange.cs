namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record CommentChange(Guid Revision, string? Text, bool Remove);
