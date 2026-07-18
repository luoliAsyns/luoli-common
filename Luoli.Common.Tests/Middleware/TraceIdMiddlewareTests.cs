using Luoli.Common.Middleware;
using Microsoft.AspNetCore.Http;

namespace Luoli.Common.Tests.Middleware;

public class TraceIdMiddlewareTests
{
    [Fact]
    public async Task ShouldGenerateTraceId_WhenHeaderMissing()
    {
        var context = new DefaultHttpContext();
        var middleware = new TraceIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        var traceId = context.Response.Headers["X-Trace-Id"].ToString();
        Assert.NotEmpty(traceId);
        Assert.Equal(32, traceId.Length); // GUID without dashes
    }

    [Fact]
    public async Task ShouldPreserveTraceId_WhenHeaderExists()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Trace-Id"] = "existing-trace-id";
        var middleware = new TraceIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        var traceId = context.Response.Headers["X-Trace-Id"].ToString();
        Assert.Equal("existing-trace-id", traceId);
    }
}
