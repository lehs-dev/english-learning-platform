using EStudy.Application.SelfStudy;
using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy;

public sealed record UpdateStudySessionRequest(
    string Action,
    string? ItemId,
    string? Value,
    bool Skip,
    int? Index,
    Guid? ExpectedRevision = null,
    Guid? RequestKey = null
)
{
    internal StudySessionAction ToAction() =>
        new(Action, ItemId, Value, Skip, Index, ExpectedRevision, RequestKey);
}
