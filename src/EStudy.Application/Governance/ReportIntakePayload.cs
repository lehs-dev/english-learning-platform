using System.Security.Cryptography;
using System.Text;
using EStudy.Application.Common;

namespace EStudy.Application.Governance;

// Preparation only, not a wire DTO or shared report aggregate. The caller must
// resolve the visible logical course and authenticated reporter before invoking
// this factory. User targets and persisted status remain behind the contract gate.
public sealed class ReportIntakePayload
{
    private ReportIntakePayload(
        Guid courseId,
        Guid requestKey,
        string reason,
        string payloadHash
    )
    {
        CourseId = courseId;
        RequestKey = requestKey;
        Reason = reason;
        PayloadHash = payloadHash;
    }

    public Guid CourseId { get; }
    public Guid RequestKey { get; }
    public string Reason { get; }
    public string PayloadHash { get; }

    public static ReportIntakePayload CreateForCourse(
        Guid courseId,
        Guid requestKey,
        string? reason
    )
    {
        if (courseId == Guid.Empty || requestKey == Guid.Empty)
            throw new UseCaseException(
                400,
                "reports.invalid_request",
                "Course and request key are required."
            );
        var normalized = reason?.Trim();
        if (string.IsNullOrEmpty(normalized) || normalized.Length > 2000)
            throw new UseCaseException(
                400,
                "reports.invalid_reason",
                "Reason must contain 1 to 2000 characters."
            );

        // Target kind and fixed-width canonical GUID delimit the payload;
        // the remainder is the exact normalized reason. A request key is
        // scoped separately to the reporter and is not part of the hash.
        byte[] bytes;
        try
        {
            bytes = new UTF8Encoding(false, true).GetBytes(
                $"course\n{courseId:D}\n{normalized}"
            );
        }
        catch (EncoderFallbackException)
        {
            throw new UseCaseException(
                400,
                "reports.invalid_reason",
                "Reason must contain valid Unicode text."
            );
        }

        return new ReportIntakePayload(
            courseId,
            requestKey,
            normalized,
            Convert.ToHexString(SHA256.HashData(bytes))
        );
    }
}
