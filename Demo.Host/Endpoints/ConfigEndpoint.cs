using Luoli.Common.Models;

namespace Demo.Host.Endpoints;

/// <summary>
/// GET /config — 返回脱敏后的运行时配置。
/// </summary>
public class ConfigEndpoint : EndpointWithoutRequest
{
    private readonly IConfiguration _config;

    public ConfigEndpoint(IConfiguration config)
    {
        _config = config;
    }

    public override void Configure()
    {
        Get("/config");
        AllowAnonymous();
        Description(d => d.WithTags("Health"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var safe = new Dictionary<string, string?>();
        foreach (var kv in _config.AsEnumerable())
        {
            if (IsSensitive(kv.Key)) continue;
            safe[kv.Key] = kv.Value;
        }

        await SendAsync(ApiResponse<Dictionary<string, string?>>.Success(safe), cancellation: ct);
    }

    private static bool IsSensitive(string key)
    {
        var lower = key.ToLowerInvariant();
        return lower.Contains("password") || lower.Contains("secret")
            || lower.Contains("key") || lower.Contains("token")
            || lower.Contains("connectionstring");
    }
}
