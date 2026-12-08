using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace SkillHorizon.Web;

/// <summary>
/// Slice 20.3. A person taking a sitting sends an answer every half minute or
/// so and opens up to a few panels per question. The limit is far above that
/// and far below what a script hammering the endpoints would send. It is kept
/// per person, so a thousand people behind one office address are not
/// throttled together; anyone not signed in shares one bucket per address.
/// </summary>
public static class SittingLimits
{
    public const string Policy = "sitting";

    public static IServiceCollection AddSittingLimits(this IServiceCollection services, IConfiguration configuration)
    {
        var perMinute = configuration.GetValue("SkillHorizon:RateLimit:SittingPerMinute", 60);
        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "10";
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new { error = "Too many requests. Wait a few seconds and try again." },
                    cancellationToken).ConfigureAwait(false);
            };
            limiter.AddPolicy(Policy, http =>
            {
                var subject = http.User.FindFirst("sub")?.Value;
                var key = string.IsNullOrWhiteSpace(subject)
                    ? "ip:" + (http.Connection.RemoteIpAddress?.ToString() ?? "unknown")
                    : "person:" + subject;
                return RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = perMinute,
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 6,
                    QueueLimit = 0
                });
            });
        });
        return services;
    }
}
