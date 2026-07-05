# Luoli.Common

.NET 10 通用基础类库，为所有业务项目提供统一的基础能力。

## 功能

| 模块 | 说明 |
|------|------|
| 结构化日志 | Serilog + File Sink（本地） + 可选 Loki Sink |
| 校验 | FluentValidation，自动扫描 Validator |
| 中介者 | MediatR，自动扫描 Handler |
| 全局异常处理 | 统一 errorCode，BusinessException / ValidationException / 未知异常分级处理 |
| 标准 API 响应 | `ApiResponse<T>` 统一包装，ActionFilter 自动转换 |
| Prometheus 指标 | Runtime 指标 + `/metrics` 端点 |
| S3 对象存储 | `IObjectStorage` 抽象，AWS SDK 实现，兼容 MinIO/RustFS |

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

## 日志使用

```csharp
// 瞬时日志
logger.LogStructured("UserLogin", input: new { userId }, output: new { ok = true });

// 带耗时操作
using var op = logger.BeginTimed("OrderProcess", input: new { orderId });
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

## API 响应格式

```json
{
  "data": { ... },
  "ok": true,
  "msg": "Success",
  "errorCode": 0
}
```
