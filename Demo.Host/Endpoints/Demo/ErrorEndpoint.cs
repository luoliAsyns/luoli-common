using Luoli.Common.Models;

namespace Demo.Host.Endpoints.Demo;

/// <summary>
/// GET /demo/error — 抛出 BusinessException，由 ExceptionMiddleware 捕获并返回 ApiResponse。
/// </summary>
public class ErrorEndpoint : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/v1/demo/error");
        AllowAnonymous();
        Description(d => d.WithTags("Demo"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        throw new BusinessException(4000, "This is a demo business exception.");
    }
}
