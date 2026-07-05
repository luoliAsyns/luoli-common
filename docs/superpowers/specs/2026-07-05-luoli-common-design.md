# Luoli.Common 设计规格

> 日期：2026-07-05 | 状态：已确认 | 目标框架：.NET 10

---

## 1. 概述

`Luoli.Common` 是一个 .NET 10 类库，为所有业务项目提供统一的基础能力：结构化日志、校验、中介者、全局异常处理、标准 API 响应、Prometheus 指标、S3 对象存储。通过单一扩展方法 `builder.AddLuoliCommon(options)` 一键注册。

## 2. 项目结构

单项目 `Luoli.Common.csproj`，NuGet 包形式发布。

```
Luoli.Common/
├── Luoli.Common.csproj
├── Models/
│   ├── ApiResponse.cs
│   ├── ApiListResponse.cs
│   └── ErrorCode.cs
├── Logging/
│   ├── LoggingOptions.cs
│   ├── LoggingExtensions.cs
│   └── Enrichers/
│       ├── AppNameEnricher.cs
│       ├── InputOutputEnricher.cs
│       └── CostTimeTracker.cs
├── Validation/
│   └── ValidationExtensions.cs
├── Mediator/
│   └── MediatorExtensions.cs
├── Middleware/
│   ├── ExceptionMiddleware.cs
│   ├── ApiResponseFilter.cs
│   └── LuoliCommonExtensions.cs
├── Metrics/
│   └── MetricsExtensions.cs
└── Storage/
    ├── IObjectStorage.cs
    ├── S3ObjectStorage.cs
    └── S3Options.cs
```

## 3. Error Code 分段

| 范围 | 归属 | 说明 |
|------|------|------|
| 0000-0999 | Luoli.Common | 成功 / 信息 |
| 1000-1999 | Luoli.Common | 通用校验 / 客户端错误 |
| 2000-2999 | Luoli.Common | 通用服务端 / 基础设施错误 |
| 3000-3999 | Luoli.Common | 预留 |
| 4000-8999 | 业务项目 | 业务自定义错误码 |
| 9000-9999 | Luoli.Common | 未知 / 未分类 |

**内置错误码：**

| Code | Name | 说明 |
|------|------|------|
| 0 | Success | 成功 |
| 1000 | ValidationError | FluentValidation 校验失败 |
| 1001 | BadRequest | 请求格式错误 |
| 1002 | NotFound | 资源不存在 |
| 2000 | InternalError | 未处理异常 |
| 2001 | ServiceUnavailable | 下游服务不可用 |
| 9999 | Unknown | 未分类错误 |

## 4. 结构化日志

### 4.1 配置 DTO

```csharp
public class LoggingOptions
{
    public string LogFolder { get; set; } = "logs";
    public int RetentionDays { get; set; } = 30;
    public string? LokiUrl { get; set; }  // null/空 → 不发送 Loki
}
```

### 4.2 日志结构

每条日志包含：

| 字段 | 来源 | 说明 |
|------|------|------|
| AppName | 配置 | 应用名称 |
| Content | 消息模板 | 人类可读消息 |
| SourceFile | Enricher | 调用文件路径 |
| Timestamp | Serilog | UTC ISO 8601 |
| Input | Enricher | 序列化的输入参数 |
| Output | Enricher | 序列化的结果 |
| CostTime | Enricher | 耗时毫秒（仅非瞬时操作） |

### 4.3 Sink 路由

- **File Sink** — 始终启用，按天滚动，按 RetentionDays 保留
- **Loki Sink** — 仅当 LokiUrl 非空时启用

### 4.4 使用方式

```csharp
// 瞬时日志（无 CostTime）
logger.LogInfo("UserLogin", input: new { userId }, output: new { success = true });

// 带耗时操作
using var op = logger.BeginTimed("OrderProcessing", input: new { orderId });
op.Complete(output: new { status = "shipped" });
```

## 5. FluentValidation

- 注册 `FluentValidation`，自动扫描入口程序集的 `IValidator<T>` 实现
- 校验失败抛出 `ValidationException`，由全局异常中间件捕获 → errorCode 1000

## 6. MediatR

- 注册 `MediatR`，自动扫描入口程序集的 `IRequestHandler<,>` 实现
- 行为管线（Pipeline Behavior）预留扩展点，业务项目可追加

## 7. 全局异常处理中间件

```
Request → ExceptionMiddleware → ... → Controller
              ├─ BusinessException (已知)  → ApiResponse + errorCode + Warn 日志
              ├─ ValidationException       → ApiResponse 1000 + Warn 日志
              └─ Exception (未知)          → ApiResponse 2000 + Fatal 日志 + 完整 dump
```

- 未知异常 dump 完整上下文：Request body、Headers、StackTrace、InnerException 链
- 异常计数器递增 `exceptions_total`（按 errorCode/type 打标签）

## 8. 标准 API 响应

### 8.1 模型

```csharp
public class ApiResponse<T>
{
    public T? Data { get; set; }
    public bool Ok { get; set; }
    public string Msg { get; set; } = "";
    public int ErrorCode { get; set; }
}
```

列表变体 `ApiListResponse<T>` 额外包含 `TotalCount`。

### 8.2 自动包装

Controller 返回普通 DTO — 由 `ApiResponseFilter`（Action Filter）自动包装为 `ApiResponse<T>`。Controller 无需感知包装逻辑。

## 9. Prometheus Metrics

### 9.1 默认 Runtime 指标

| 指标名 | 类型 | 描述 |
|--------|------|------|
| `process_cpu_usage_percent` | Gauge | 进程 CPU 占用率 |
| `process_memory_mb` | Gauge | 进程内存 (MB) |
| `process_thread_count` | Gauge | 线程数 |
| `gc_collection_count` | Counter | GC 回收次数（分 gen0/1/2） |
| `http_requests_total` | Counter | HTTP 请求总数（分 method/status/endpoint） |
| `http_request_duration_ms` | Histogram | HTTP 请求耗时分布 |
| `exceptions_total` | Counter | 异常总数（分 errorCode/type） |

通过 `/metrics` 端点暴露。业务项目通过标准 `prometheus-net` API 自行添加。

## 10. S3 对象存储

### 10.1 接口

```csharp
public interface IObjectStorage
{
    Task UploadAsync(string bucket, string key, Stream stream, CancellationToken ct = default);
    Task<Stream> DownloadAsync(string bucket, string key, CancellationToken ct = default);
    Task DeleteAsync(string bucket, string key, CancellationToken ct = default);
    Task CopyAsync(string sourceBucket, string sourceKey, string destBucket, string destKey, CancellationToken ct = default);
    Task MoveAsync(string sourceBucket, string sourceKey, string destBucket, string destKey, CancellationToken ct = default);
    Task<string> GetPresignedUrlAsync(string bucket, string key, TimeSpan expiry, CancellationToken ct = default);
}
```

### 10.2 配置 DTO

```csharp
public class S3Options
{
    public string Endpoint { get; set; } = "";
    public string AccessKey { get; set; } = "";
    public string SecretKey { get; set; } = "";
    public string Region { get; set; } = "us-east-1";
    public bool UseSsl { get; set; } = false;
}
```

### 10.3 实现

使用 `AWSSDK.S3`，配合自托管 S3 兼容服务（MinIO / RustFS 等）。

### 10.4 注册逻辑

`options.S3 != null` 时才注册 `IObjectStorage` → `S3ObjectStorage`，否则跳过。

## 11. 注册入口

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.AddLuoliCommon(options =>
{
    options.AppName = "MyService";

    // 日志（必填）
    options.Logging = new LoggingOptions
    {
        LogFolder = "logs",
        RetentionDays = 30,
        LokiUrl = null
    };

    // S3（可选，null 不注册）
    options.S3 = new S3Options
    {
        Endpoint = "http://localhost:9000",
        AccessKey = "minioadmin",
        SecretKey = "minioadmin"
    };
});

var app = builder.Build();
app.UseLuoliCommon(); // 异常处理中间件 + /metrics 端点
```

### `AddLuoliCommon` 内部执行：

1. 注册 `LoggingOptions`，配置 Serilog（File Sink + 可选 Loki Sink）
2. 注册 `FluentValidation`，自动扫描入口程序集
3. 注册 `MediatR`，自动扫描入口程序集
4. 注册 `ExceptionMiddleware`
5. 注册 `ApiResponseFilter`
6. 注册 Prometheus metrics + Runtime 指标采集
7. 如果 `options.S3 != null`，注册 `IObjectStorage`

## 12. 依赖包

| 包 | 用途 |
|----|------|
| `Serilog.AspNetCore` | 日志核心 + ASP.NET 集成 |
| `Serilog.Sinks.File` | 本地文件 Sink |
| `Serilog.Sinks.Loki` (条件) | Loki Sink（仅在 LokiUrl 非空时使用） |
| `FluentValidation.AspNetCore` | 校验 |
| `MediatR` | 中介者 |
| `prometheus-net.AspNetCore` | Metrics |
| `AWSSDK.S3` | S3 对象存储 |
