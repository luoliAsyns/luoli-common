using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Luoli.Common.Middleware;

/// <summary>
/// TraceId 中间件：确保每个 HTTP 请求都携带 X-Trace-Id。
/// 如果请求头中已存在则透传，否则生成一个新的 GUID。
/// 响应头中始终包含 X-Trace-Id。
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

        await _next(context);
    }
}
