namespace EStudy.Application.Common;

public sealed class UseCaseException(
    int status,
    string code,
    string message,
    IReadOnlyDictionary<string, object?>? details = null
) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;

    // Extra Problem Details extensions, e.g. the mode of the session a
    // start conflicts with, so the client can offer the right next step.
    public IReadOnlyDictionary<string, object?>? Details { get; } = details;
}
