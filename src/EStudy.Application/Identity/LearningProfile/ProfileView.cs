namespace EStudy.Application.Identity;

public sealed record ProfileView(Guid AccountId, LearningProfileDto? Profile);
