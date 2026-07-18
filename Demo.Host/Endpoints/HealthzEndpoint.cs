using Luoli.Common.Models;

namespace Demo.Host.Endpoints;

/// <summary>
/// GET /healthz — 健康检查，供 Docker/K8s 探针使用。
/// </summary>
public class HealthzEndpoint : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/healthz");
        AllowAnonymous();
        Description(d => d.WithTags("Health"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        await SendAsync(ApiResponse.Success("healthy"), cancellation: ct);
    }
}
