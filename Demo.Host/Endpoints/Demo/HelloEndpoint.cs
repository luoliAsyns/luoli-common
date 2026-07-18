using Demo.Host;
using Luoli.Common.Models;

namespace Demo.Host.Endpoints.Demo;

/// <summary>
/// GET /demo/hello — 返回 greeting，演示结构化日志。
/// </summary>
public class HelloEndpoint : EndpointWithoutRequest
{
    private readonly DemoService _service;

    public HelloEndpoint(DemoService service)
    {
        _service = service;
    }

    public override void Configure()
    {
        Get("/api/v1/demo/hello");
        AllowAnonymous();
        Description(d => d.WithTags("Demo"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var name = Query<string>("name");
        var result = _service.GetGreeting(name);
        await SendAsync(ApiResponse<string>.Success(result), cancellation: ct);
    }
}
