# Luoli.Common

.NET 10 通用基础类库，为所有业务项目提供统一的基础能力。

## 功能

| 模块 | 说明 |
|------|------|
| 结构化日志 | Serilog + File Sink（本地） + 可选 Loki Sink，自动注入 track_id / service |
| 校验 | FluentValidation，自动扫描 Validator |
| 中介者 | MediatR，自动扫描 Handler |
| 全局异常处理 | 统一 code，BusinessException / ValidationException / 未知异常 → ApiResponse |
| TraceId 中间件 | 自动生成/透传 X-Trace-Id，注入 Serilog LogContext |
| 标准 API 响应 | `ApiResponse<T>` 统一包装 `{data, ok, msg, code}` |
| Prometheus 指标 | Runtime 指标 + `/metrics` 端点 |
| S3 对象存储 | `IObjectStorage` 抽象，AWS SDK 实现，兼容 MinIO/RustFS |
| FastEndpoints | 统一版本 + 校验错误自动适配 ApiResponse |
| gRPC | Google.Protobuf + Grpc.AspNetCore 统一版本 |

## 项目结构

```
Luoli.Common/
├── Luoli.Common/          # 公共类库
│   ├── Models/            # ErrorCode, ApiResponse, BusinessException, Options
│   ├── Logging/           # Serilog 配置、结构化日志、TimedOperation
│   ├── Validation/        # FluentValidation 注册扩展
│   ├── Mediator/          # MediatR 注册扩展
│   ├── Middleware/        # ExceptionMiddleware, TraceIdMiddleware, FastEndpointsExtensions, LuoliCommonExtensions
│   ├── Metrics/           # Prometheus Runtime 指标
│   ├── Storage/           # IObjectStorage, S3ObjectStorage, S3Options
│   ├── Grpc/              # gRPC 通用拦截器
│   └── Protos/            # 通用 .proto 定义
├── Demo.Host/             # Demo WebAPI + gRPC，演示 Common 完整用法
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
        LokiUrl = null
    };
});

builder.Services.AddFastEndpoints();
builder.Services.AddGrpc();

var app = builder.Build();
app.UseLuoliCommon();
app.UseLuoliFastEndpoints();
app.MapGrpcService<MyGrpcService>();
app.Run();
```

## 必要接口

| 端点 | 方法 | 用途 |
|------|------|------|
| `/healthz` | GET | 健康检查 → `{"data":null,"ok":true,"msg":"healthy","code":0}` |
| `/metrics` | GET | Prometheus 指标（由 UseLuoliCommon 自动注册） |
| `/config` | GET | 运行时配置（脱敏） |

## Demo.Host API 文档

### GET /api/v1/demo/hello

返回问候语。

**Query Parameters:**

| 参数 | 类型 | Required | 说明 |
|------|------|----------|------|
| name | string | No | 名称 |

```bash
curl http://localhost:5000/api/v1/demo/hello?name=World
```

**响应:**
```json
{"data":"Hello, World!","ok":true,"msg":"Success","code":0}
```

### GET /api/v1/demo/items

返回示例列表。

```bash
curl http://localhost:5000/api/v1/demo/items
```

**响应:**
```json
{"data":["Item1","Item2","Item3"],"ok":true,"msg":"Success","code":0}
```

### GET /api/v1/demo/error

抛出 BusinessException，演示异常处理。

```bash
curl http://localhost:5000/api/v1/demo/error
```

**响应:**
```json
{"data":null,"ok":false,"msg":"This is a demo business exception.","code":4000}
```

### gRPC: Greeter.SayHello

```bash
grpcurl -plaintext -d '{"name":"World"}' localhost:5001 demo.host.Greeter/SayHello
```

## 业务状态码对照表

| Code | 含义 | HTTP Status | 来源 |
|------|------|-------------|------|
| `0` | 成功 | 200 | `ErrorCodes.Success` |
| `1000` | 校验失败 | 400 | `ErrorCodes.ValidationError` |
| `1001` | 请求格式错误 | 400 | `ErrorCodes.BadRequest` |
| `1002` | 资源不存在 | 404 | `ErrorCodes.NotFound` |
| `2000` | 内部服务器错误 | 500 | `ErrorCodes.InternalError` |
| `2001` | 服务不可用 | 503 | `ErrorCodes.ServiceUnavailable` |
| `4000-8999` | 业务自定义 | 400 | 业务项目自行扩展 |
| `9999` | 未知错误 | 500 | `ErrorCodes.Unknown` |

## 配置环境变量

| 变量 | 默认值 | 说明 |
|------|--------|------|
| `ASPNETCORE_ENVIRONMENT` | Production | 运行环境 |
| `LOKI_URL` | (空) | Loki 地址，空则不发送 |

## 中间件管线

| 顺序 | 中间件 | 说明 |
|------|--------|------|
| 1 | TraceIdMiddleware | 生成/透传 X-Trace-Id，注入 track_id 到 LogContext |
| 2 | ExceptionMiddleware | 全局异常捕获 → ApiResponse |

## TraceId

- Header: `X-Trace-Id`
- 透传 or 生成 GUID（32 位无连字符）
- 自动写入 Serilog `track_id` 属性
- 响应头始终包含

## 日志使用

```csharp
// 瞬时日志（自动包含 track_id / service）
logger.LogStructured("UserLogin", "用户登录", input: new { userId }, output: new { ok = true });

// 带耗时操作
using var op = logger.BeginTimed("OrderProcess", "订单处理", input: new { orderId });
await DoWorkAsync();
op.Complete(output: new { status = "done" });
```

## API 响应格式

```json
{
  "data": { ... },
  "ok": true,
  "msg": "Success",
  "code": 0
}
```

## S3 对象存储

```csharp
public class MyService
{
    private readonly IObjectStorage _storage;
    public MyService(IObjectStorage storage) => _storage = storage;

    public async Task Handle()
    {
        using var stream = File.OpenRead("file.pdf");
        await _storage.UploadAsync("my-bucket", "docs/file.pdf", stream);
        await _storage.CopyAsync("src-bucket", "file.pdf", "dst-bucket", "file.pdf");
        await _storage.MoveAsync("src-bucket", "file.pdf", "dst-bucket", "file.pdf");
    }
}
```

## Docker

```bash
docker build -f Demo.Host/Dockerfile -t luoli/demo-host:1.0.0 .
docker compose -f demo-compose.yml up -d
```
