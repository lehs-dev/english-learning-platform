using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

internal static class ApiRateLimits
{
    internal static void Configure(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddConcurrencyLimiter("demo-speech", limiter =>
        {
            limiter.PermitLimit = 2;
            limiter.QueueLimit = 0;
        });
        options.AddPolicy("development-upload", context =>
            RateLimitPartition.GetConcurrencyLimiter(
                AccountOrAddress(context),
                _ => new ConcurrencyLimiterOptions
                {
                    PermitLimit = 2,
                    QueueLimit = 0,
                }
            )
        );

        options.AddPolicy("course-review", context =>
            ReviewWindow(context, 10)
        );
        options.AddPolicy("report-intake", context => ReviewWindow(context, 5));
        options.AddPolicy("academic-comments", context =>
            FixedWindow(AccountOrAddress(context), 24, 1)
        );

        // Separate policies keep independent counters even when the limits are identical.
        foreach (
            var policy in new[]
            {
                "registration",
                "confirmation",
                "reset-password",
                "credentials",
            }
        )
            options.AddPolicy(policy, context =>
                FixedWindow(Address(context), 12, 1)
            );
        foreach (
            var policy in new[] { "confirmation-resend", "forgot-password" }
        )
            options.AddPolicy(policy, context =>
                FixedWindow(Address(context), 3, 15)
            );
    }

    private static string Address(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static string AccountOrAddress(HttpContext context) =>
        context.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? Address(context);

    private static RateLimitPartition<string> FixedWindow(
        string key,
        int limit,
        int minutes
    ) =>
        RateLimitPartition.GetFixedWindowLimiter(
            key,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit,
                Window = TimeSpan.FromMinutes(minutes),
                QueueLimit = 0,
            }
        );

    private static RateLimitPartition<string> ReviewWindow(
        HttpContext context,
        int limit
    ) =>
        RateLimitPartition.GetSlidingWindowLimiter(
            AccountOrAddress(context),
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = limit,
                Window = TimeSpan.FromMinutes(10),
                SegmentsPerWindow = 10,
                QueueLimit = 0,
            }
        );
}
