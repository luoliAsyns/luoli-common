using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Serilog;
using Serilog.Context;

namespace Luoli.Common.Middleware;

/// <summary>
/// TraceId 中间件：确保每个 HTTP 请求都携带 X-Trace-Id。
/// 同时将 track_id 注入 Serilog LogContext，使后续所有日志自动携带。
/// </summary>
public class TraceIdMiddleware
{
    private readonly RequestDelegate _next;

    public TraceIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        const string header = "X-Trace-Id";

        if (!context.Request.Headers.TryGetValue(header, out var traceId) ||
            StringValues.IsNullOrEmpty(traceId))
        {
            traceId = Guid.NewGuid().ToString("N");
            context.Request.Headers[header] = traceId;
        }

        context.Response.Headers[header] = traceId!;

        using (LogContext.PushProperty("track_id", traceId!))
        {
            await _next(context);
        }
    }
}
