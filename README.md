# Luoli.Common

.NET 10 通用基础类库，为所有业务项目提供统一的基础能力。

## 功能

| 模块 | 说明 |
|------|------|
| 结构化日志 | Serilog + File Sink（本地） + 可选 Loki Sink |
| 校验 | FluentValidation，自动扫描 Validator |
| 中介者 | MediatR，自动扫描 Handler |
| 全局异常处理 | 统一 errorCode，BusinessException / ValidationException / 未知异常 → ApiResponse |
| TraceId 中间件 | 自动生成或透传 X-Trace-Id |
| 标准 API 响应 | `ApiResponse<T>` 统一包装，FastEndpoints 校验错误自动适配 |
| Prometheus 指标 | Runtime 指标 + `/metrics` 端点 |
| S3 对象存储 | `IObjectStorage` 抽象，AWS SDK 实现，兼容 MinIO/RustFS |
| FastEndpoints | 统一版本依赖（不做注册，由业务项目自行使用） |

## 项目结构

```
Luoli.Common/
├── Luoli.Common/          # 公共类库
│   ├── Models/            # ErrorCode, ApiResponse, BusinessException, Options
│   ├── Logging/           # Serilog 配置、结构化日志、TimedOperation
│   ├── Validation/        # FluentValidation 注册扩展
│   ├── Mediator/          # MediatR 注册扩展
│   ├── Middleware/        # ExceptionMiddleware, TraceIdMiddleware, LuoliCommonExtensions
│   ├── Metrics/           # Prometheus Runtime 指标
│   └── Storage/           # IObjectStorage, S3ObjectStorage, S3Options
├── Demo.Host/             # Demo WebAPI，演示 Common 用法
└── Luoli.Common.Tests/    # 单元测试 (xUnit)
```

## 快速开始

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.AddLuoliCommon(options =>
{
    options.AppName = "MyService";
    options.Logging = new LoggingOptions
    {
        LogFolder = "logs",
        RetentionDays = 30,
        LokiUrl = null           // 可选，空则不发送
    };
    options.S3 = new S3Options   // 可选，null 则不注册
    {
        Endpoint = "http://localhost:9000",
        AccessKey = "minioadmin",
        SecretKey = "minioadmin"
    };
});

var app = builder.Build();
app.UseLuoliCommon();

app.MapControllers();
app.Run();
```

## 中间件管线

`UseLuoliCommon()` 按以下顺序注册中间件：

| 顺序 | 中间件 | 说明 |
|------|--------|------|
| 1 | TraceIdMiddleware | 生成/透传 X-Trace-Id |
| 2 | ExceptionMiddleware | 全局异常捕获，统一 ApiResponse |
| 3 | UseHttpMetrics | Prometheus HTTP 请求指标 |
| 4 | MapMetrics | `/metrics` 端点 |

## TraceId

每个请求自动携带 `X-Trace-Id` 头：
- 请求头中已存在 → 透传
- 请求头中不存在 → 生成 GUID（无连字符，32 位）
- 响应头始终包含 `X-Trace-Id`

## 日志使用

```csharp
// 瞬时日志
logger.LogStructured("UserLogin", "用户登录", input: new { userId }, output: new { ok = true });

// 带耗时操作
using var op = logger.BeginTimed("OrderProcess", "订单处理", input: new { orderId });
await DoWorkAsync();
op.Complete(output: new { status = "done" });
```

## Error Code 分段

| 范围 | 说明 |
|------|------|
| 0-999 | 成功/信息 |
| 1000-1999 | 客户端错误（校验、请求格式等） |
| 2000-2999 | 服务端错误 |
| 3000-3999 | 预留 |
| 4000-8999 | **业务项目自定义** |
| 9000-9999 | 未分类 |

## API 响应格式

统一使用 `ApiResponse<T>` 格式：

```json
{
  "data": { ... },
  "ok": true,
  "msg": "Success",
  "errorCode": 0
}
```

- 成功：Endpoints 返回 `ApiResponse<T>.Success(data)`
- 校验失败：FastEndpoints `Errors.ResponseBuilder` → `ApiResponse.Fail(1000, ...)`
- 业务异常：`ExceptionMiddleware` 捕获 → `ApiResponse.Fail(errorCode, ...)`
- 未知异常：`ExceptionMiddleware` → `ApiResponse.Fail(2000, "Internal Server Error")`

## S3 对象存储

```csharp
public class MyService
{
    private readonly IObjectStorage _storage;
    public MyService(IObjectStorage storage) => _storage = storage;

    public async Task Handle()
    {
        // 上传
        using var stream = File.OpenRead("file.pdf");
        await _storage.UploadAsync("my-bucket", "docs/file.pdf", stream);

        // S3 内部复制（不经过本地）
        await _storage.CopyAsync("src-bucket", "file.pdf", "dst-bucket", "file.pdf");

        // S3 内部移动
        await _storage.MoveAsync("src-bucket", "file.pdf", "dst-bucket", "file.pdf");
    }
}
```
