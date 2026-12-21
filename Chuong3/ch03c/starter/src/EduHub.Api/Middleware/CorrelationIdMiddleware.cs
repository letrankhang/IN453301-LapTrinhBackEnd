using Serilog.Context;

namespace EduHub.Api.Middleware;

/// <summary>
/// Gives every request a correlation id: reuse the one sent by the client (X-Correlation-Id) or create a new one,
/// echo it in the response, and attach it to every log event written while the request is handled.
/// </summary>
public class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    private const int MaxLength = 64;

    private readonly RequestDelegate _next;
    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var sent = ctx.Request.Headers[HeaderName].ToString();
        var id = IsSafe(sent) ? sent : Guid.NewGuid().ToString("N");

        // Set when the response starts: the exception handler clears headers that were written earlier.
        ctx.Response.OnStarting(() =>
        {
            ctx.Response.Headers[HeaderName] = id;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", id))
            await _next(ctx);
    }

    /// <summary>The value ends up in log files, so only harmless characters are accepted (no log injection).</summary>
    private static bool IsSafe(string id)
        => id.Length is > 0 and <= MaxLength && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}
