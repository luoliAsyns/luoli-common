using Luoli.Common.Models;

namespace Demo.Host.Endpoints.Demo;

/// <summary>
/// GET /demo/items — 返回列表，演示 ApiResponse 包装。
/// </summary>
public class ItemsEndpoint : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/v1/demo/items");
        AllowAnonymous();
        Description(d => d.WithTags("Demo"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var items = new List<string> { "Item1", "Item2", "Item3" };
        await SendAsync(ApiResponse<List<string>>.Success(items), cancellation: ct);
    }
}
