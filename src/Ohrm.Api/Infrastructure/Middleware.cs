using Ohrm.Core.Api;

namespace Ohrm.Api.Infrastructure;

/// <summary>Turns <see cref="ApiException"/> (and anything unexpected) into the standard error body. Details of unexpected errors are only logged.</summary>
public sealed class ApiExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiExceptionMiddleware> _logger;

    public ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ApiException ex) when (!context.Response.HasStarted)
        {
            await WriteAsync(context, ex.Status, ex.Message, ex.ErrorData);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // the client went away; nothing to report
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            _logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteAsync(context, 500, "Unexpected Error", null);
        }
    }

    private static Task WriteAsync(HttpContext context, int status, string message, object? data)
    {
        context.Response.Clear();
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new ApiErrorEnvelope(status, message, data), context.RequestAborted);
    }
}

/// <summary>
/// CSRF defence for the cookie session, in addition to SameSite cookies. A state-changing request (POST/PUT/PATCH/DELETE) is rejected when
/// the browser says it is cross-site, or when its <c>Origin</c> is neither this server's own origin nor in <c>Security:AllowedOrigins</c>.
/// Requests without <c>Origin</c> and without <c>Sec-Fetch-Site</c> (non-browser clients) are not affected: they cannot carry the victim's cookie.
/// </summary>
public sealed class OriginCheckMiddleware
{
    private static readonly HashSet<string> SafeMethods = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD", "OPTIONS", "TRACE" };

    private readonly RequestDelegate _next;
    private readonly HashSet<string> _allowedOrigins;

    public OriginCheckMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        var configured = configuration.GetSection("Security:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
        _allowedOrigins = new HashSet<string>(configured.Select(o => o.TrimEnd('/')), StringComparer.OrdinalIgnoreCase);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!SafeMethods.Contains(context.Request.Method) && !IsAllowed(context.Request))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new ApiErrorEnvelope(403, "Cross-origin request rejected"), context.RequestAborted);
            return;
        }
        await _next(context);
    }

    private bool IsAllowed(HttpRequest request)
    {
        var origin = request.Headers["Origin"].ToString().TrimEnd('/');
        if (!string.IsNullOrEmpty(origin))
        {
            var own = request.Scheme + "://" + request.Host.Value;
            return string.Equals(origin, own, StringComparison.OrdinalIgnoreCase) || _allowedOrigins.Contains(origin);
        }
        var fetchSite = request.Headers["Sec-Fetch-Site"].ToString();
        return !string.Equals(fetchSite, "cross-site", StringComparison.OrdinalIgnoreCase);
    }
}
