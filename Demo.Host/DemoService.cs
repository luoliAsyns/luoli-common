using Luoli.Common.Logging;

namespace Demo.Host;

/// <summary>
/// Demo 业务服务，演示 BusinessException 与结构化日志。
/// </summary>
public class DemoService
{
    private readonly ILogger<DemoService> _logger;

    public DemoService(ILogger<DemoService> logger)
    {
        _logger = logger;
    }

    public string GetGreeting(string? name)
    {
        using var op = _logger.BeginTimed(
            @event: "GetGreeting",
            content: "Get greeting",
            input: new { Name = name });
        var result = $"Hello, {name ?? "World"}!";
        op.Complete(result);
        return result;
    }
}
