using Luoli.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace Demo.Host.Controllers;

/// <summary>
/// Demo 控制器，演示 ApiResponse 自动包装、BusinessException、结构化日志。
/// </summary>
[ApiController]
[Route("[controller]")]
public class DemoController : ControllerBase
{
    private readonly DemoService _service;

    public DemoController(DemoService service)
    {
        _service = service;
    }

    /// <summary>
    /// 正常返回：自动包装为 ApiResponse&lt;string&gt;。
    /// </summary>
    [HttpGet("hello")]
    public string Hello([FromQuery] string? name)
    {
        return _service.GetGreeting(name);
    }

    /// <summary>
    /// 列表返回：自动包装为 ApiResponse&lt;List&lt;string&gt;&gt;。
    /// </summary>
    [HttpGet("items")]
    public List<string> Items()
    {
        return ["Item1", "Item2", "Item3"];
    }

    /// <summary>
    /// 业务异常：由 ExceptionMiddleware 捕获并返回 ApiResponse。
    /// </summary>
    [HttpGet("error")]
    public string Error()
    {
        throw new BusinessException(4000, "This is a demo business exception.");
    }
}
