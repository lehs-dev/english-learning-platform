namespace EStudy.Application.Media;

public sealed record MediaUploadRights(
    bool OwnsRights = false,
    string? Attribution = null
);
