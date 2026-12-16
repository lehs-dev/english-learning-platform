using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

internal static class FeedbackRules
{
    internal static void Page(int page)
    {
        if (page < 1 || page > 1000)
            throw new UseCaseException(
                400,
                "reports.invalid_page",
                "Invalid page."
            );
    }

    internal static void Expect(Guid actor, Guid expected, Guid key)
    {
        if (actor != expected)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Refresh current account."
            );
        if (key == Guid.Empty)
            throw new UseCaseException(
                400,
                "reports.invalid_request",
                "Request key required."
            );
    }

    internal static string Hash<T>(T value)
    {
        try
        {
            return Convert.ToHexString(
                SHA256.HashData(
                    new UTF8Encoding(false, true).GetBytes(
                        JsonSerializer.Serialize(value)
                    )
                )
            );
        }
        catch (EncoderFallbackException)
        {
            throw new UseCaseException(
                400,
                "reports.invalid_request",
                "Invalid text."
            );
        }
    }

    internal static T Domain<T>(Func<T> action)
    {
        try
        {
            return action();
        }
        catch (DomainException ex)
        {
            throw new UseCaseException(
                ex.Code
                    is "reports.concurrent_update"
                        or "reports.terminal_state"
                        or "reports.invalid_transition"
                        or "guided.relationship_conflict"
                        or "guided.stale_offering"
                        or "teacher_profile.conflict"
                    ? 409
                    : 400,
                ex.Code,
                ex.Message
            );
        }
    }

    internal static UseCaseException Missing() =>
        new(404, "reports.not_found", "Resource unavailable.");

    internal static UseCaseException Conflict() =>
        new(409, "reports.request_conflict", "Request key was already used.");

    internal static UseCaseException Limited() =>
        new(429, "reports.rate_limit", "Too many operations. Try again later.");
}
