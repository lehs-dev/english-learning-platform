namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record NewComment(Guid RequestId, Guid? ParentId, string? Text);
