using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed record ActivePublication(
    PublicationWindow Window,
    int VersionNumber,
    bool IsBlocked = false
);
