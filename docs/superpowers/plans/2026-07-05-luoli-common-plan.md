# Luoli.Common 实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 构建 Luoli.Common .NET 10 类库，通过 `builder.AddLuoliCommon(options)` 一键注册所有基础能力。

**Architecture:** 单项目类库，ASP.NET Core 中间件模式，每个模块通过 `IServiceCollection` 扩展注册，最后由 `LuoliCommonExtensions` 统一汇聚。

**Tech Stack:** .NET 10, Serilog, FluentValidation, MediatR, prometheus-net, AWSSDK.S3

## Global Constraints

- 目标框架: `net10.0`
- 命名空间根: `Luoli.Common`
- 不使用 `luoli_` 前缀（metrics 指标名）
- Error code 分段: 0-999 通用, 1000-1999 客户端错误, 2000-2999 服务端错误, 4000-8999 业务项目自定义
- LokiUrl 为空时跳过 Loki Sink 注册
- S3Options 为 null 时跳过 IObjectStorage 注册
- API 响应由 ActionFilter 自动包装，Controller 返回原始 DTO

---

### Task 1: 项目脚手架与目录结构

**Files:**
- Create: `Luoli.Common/Luoli.Common.csproj`
- Create: 所有子目录结构

**Interfaces:**
- Produces: 可编译的空项目结构

- [ ] **Step 1: 创建解决方案和项目**

```bash
cd E:\Code\repos\Luoli.Common
dotnet new sln -n Luoli.Common
dotnet new classlib -n Luoli.Common -f net10.0
dotnet sln add Luoli.Common/Luoli.Common.csproj
```

- [ ] **Step 2: 创建所有子目录**

```bash
mkdir -p Luoli.Common/Models
mkdir -p Luoli.Common/Logging/Enrichers
mkdir -p Luoli.Common/Validation
mkdir -p Luoli.Common/Mediator
mkdir -p Luoli.Common/Middleware
mkdir -p Luoli.Common/Metrics
mkdir -p Luoli.Common/Storage
```

- [ ] **Step 3: 配置 .csproj 与所有 NuGet 引用**

写入 `Luoli.Common/Luoli.Common.csproj`：

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <RootNamespace>Luoli.Common</RootNamespace>
    <AssemblyName>Luoli.Common</AssemblyName>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <Version>1.0.0</Version>
    <Authors>Luoli</Authors>
    <Description>Luoli 通用基础类库：结构化日志、校验、中介者、全局异常处理、标准API响应、Prometheus指标、S3对象存储</Description>
    <PackageLicenseExpression>MIT</PackageLicenseExpression>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Serilog.AspNetCore" Version="9.0.0" />
    <PackageReference Include="Serilog.Sinks.File" Version="7.0.0" />
    <PackageReference Include="Serilog.Sinks.Grafana.Loki" Version="8.3.0" />
    <PackageReference Include="FluentValidation.AspNetCore" Version="11.3.0" />
    <PackageReference Include="FluentValidation.DependencyInjectionExtensions" Version="11.11.0" />
    <PackageReference Include="MediatR" Version="12.5.0" />
    <PackageReference Include="prometheus-net.AspNetCore" Version="8.2.1" />
    <PackageReference Include="AWSSDK.S3" Version="3.7.416.2" />
  </ItemGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

</Project>
```

- [ ] **Step 4: 删除默认 Class1.cs，添加 GlobalUsings.cs**

```bash
rm Luoli.Common/Class1.cs
```

写入 `Luoli.Common/GlobalUsings.cs`：

```csharp
global using System.Collections.Concurrent;
global using System.Diagnostics;
global using System.Runtime.CompilerServices;
global using System.Text.Json;
```

- [ ] **Step 5: 编译验证**

```bash
dotnet build Luoli.Common/Luoli.Common.csproj
```

Expected: Build succeeded.

---

### Task 2: 核心模型（ErrorCode / ApiResponse / BusinessException / Options）

**Files:**
- Create: `Luoli.Common/Models/ErrorCode.cs`
- Create: `Luoli.Common/Models/ApiResponse.cs`
- Create: `Luoli.Common/Models/ApiListResponse.cs`
- Create: `Luoli.Common/Models/BusinessException.cs`
- Create: `Luoli.Common/Models/LuoliCommonOptions.cs`

**Interfaces:**
- Produces:
  - `ErrorCodes` static class with const int fields and `GetMessage(int)` helper
  - `ApiResponse<T>` class with `Data`, `Ok`, `Msg`, `ErrorCode` + factory methods
  - `ApiResponse` non-generic class
  - `ApiListResponse<T>` with additional `TotalCount`
  - `BusinessException` with `ErrorCode` property
  - `LuoliCommonOptions` with `AppName`, `Logging`, `S3`

- [ ] **Step 1: 创建 ErrorCode.cs**

写入 `Luoli.Common/Models/ErrorCode.cs`：

```csharp
namespace Luoli.Common.Models;

/// <summary>
/// 通用错误码定义。业务项目应在 4000-8999 范围内自行扩展。
/// </summary>
public static class ErrorCodes
{
    // -- 成功 --
    public const int Success = 0;

    // -- 客户端错误 (1000-1999) --
    public const int ValidationError = 1000;
    public const int BadRequest = 1001;
    public const int NotFound = 1002;

    // -- 服务端错误 (2000-2999) --
    public const int InternalError = 2000;
    public const int ServiceUnavailable = 2001;

    // -- 未分类 --
    public const int Unknown = 9999;

    public static string GetMessage(int errorCode) => errorCode switch
    {
        Success => "Success",
        ValidationError => "Validation Error",
        BadRequest => "Bad Request",
        NotFound => "Not Found",
        InternalError => "Internal Server Error",
        ServiceUnavailable => "Service Unavailable",
        Unknown => "Unknown Error",
        _ => errorCode is >= 4000 and <= 8999
            ? "Business Error"
            : "Unknown Error"
    };
}
```

- [ ] **Step 2: 创建 ApiResponse.cs**

写入 `Luoli.Common/Models/ApiResponse.cs`：

```csharp
namespace Luoli.Common.Models;

/// <summary>
/// 标准 API 响应模型。
/// </summary>
public class ApiResponse<T>
{
    public T? Data { get; set; }
    public bool Ok { get; set; }
    public string Msg { get; set; } = "";
    public int ErrorCode { get; set; }

    public static ApiResponse<T> Success(T data, string msg = "Success")
        => new() { Data = data, Ok = true, Msg = msg, ErrorCode = ErrorCodes.Success };

    public static ApiResponse<T> Fail(int errorCode, string? msg = null)
        => new() { Ok = false, Msg = msg ?? ErrorCodes.GetMessage(errorCode), ErrorCode = errorCode };
}

/// <summary>
/// 非泛型 ApiResponse，用于无返回数据的场景。
/// </summary>
public class ApiResponse : ApiResponse<object?>
{
    public static new ApiResponse Success(string msg = "Success")
        => new() { Ok = true, Msg = msg, ErrorCode = ErrorCodes.Success };

    public static new ApiResponse Fail(int errorCode, string? msg = null)
        => new() { Ok = false, Msg = msg ?? ErrorCodes.GetMessage(errorCode), ErrorCode = errorCode };
}
```

- [ ] **Step 3: 创建 ApiListResponse.cs**

写入 `Luoli.Common/Models/ApiListResponse.cs`：

```csharp
namespace Luoli.Common.Models;

/// <summary>
/// 列表 API 响应模型，额外包含 TotalCount。
/// </summary>
public class ApiListResponse<T>
{
    public List<T> Data { get; set; } = [];
    public int TotalCount { get; set; }
    public bool Ok { get; set; }
    public string Msg { get; set; } = "";
    public int ErrorCode { get; set; }

    public static ApiListResponse<T> Success(List<T> data, int totalCount, string msg = "Success")
        => new() { Data = data, TotalCount = totalCount, Ok = true, Msg = msg, ErrorCode = ErrorCodes.Success };

    public static ApiListResponse<T> Fail(int errorCode, string? msg = null)
        => new() { Ok = false, Msg = msg ?? ErrorCodes.GetMessage(errorCode), ErrorCode = errorCode };
}
```

- [ ] **Step 4: 创建 BusinessException.cs**

写入 `Luoli.Common/Models/BusinessException.cs`：

```csharp
namespace Luoli.Common.Models;

/// <summary>
/// 已知业务异常，由全局异常中间件捕获并映射为对应的 errorCode。
/// </summary>
public class BusinessException : Exception
{
    public int ErrorCode { get; }

    public BusinessException(int errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }

    public BusinessException(int errorCode, string message, Exception inner) : base(message, inner)
    {
        ErrorCode = errorCode;
    }
}
```

- [ ] **Step 5: 创建 LuoliCommonOptions.cs**

写入 `Luoli.Common/Models/LuoliCommonOptions.cs`：

```csharp
using Luoli.Common.Logging;
using Luoli.Common.Storage;

namespace Luoli.Common.Models;

/// <summary>
/// AddLuoliCommon 配置入口。
/// </summary>
public class LuoliCommonOptions
{
    /// <summary>
    /// 应用名称，用于日志 AppName 字段和 Prometheus 标签。
    /// </summary>
    public string AppName { get; set; } = "LuoliApp";

    /// <summary>
    /// 日志配置。非必填，为 null 时仅使用控制台日志。
    /// </summary>
    public LoggingOptions? Logging { get; set; }

    /// <summary>
    /// S3 对象存储配置。为 null 时不注册 IObjectStorage。
    /// </summary>
    public S3Options? S3 { get; set; }
}
```

- [ ] **Step 6: 编译验证**

```bash
dotnet build Luoli.Common/Luoli.Common.csproj
```

Expected: Build succeeded.

---

### Task 3: 日志模块（Options + Serilog 配置 + 结构化日志扩展）

**Files:**
- Create: `Luoli.Common/Logging/LoggingOptions.cs`
- Create: `Luoli.Common/Logging/LoggingExtensions.cs`
- Create: `Luoli.Common/Logging/TimedOperation.cs`

**Interfaces:**
- Consumes: `Luoli.Common.Models` (无直接依赖类型，但处于同一程序集)
- Produces:
  - `LoggingOptions` DTO (LogFolder, RetentionDays, LokiUrl)
  - `LoggerConfiguration.ConfigureLuoliLogging(LoggingOptions, appName)` 扩展方法
  - `ILogger.LogStructured(content, input?, output?, sourceFile?)` 扩展方法
  - `ILogger.BeginTimed(content, input?, sourceFile?)` → `TimedOperation`
  - `TimedOperation.Complete(output?)` + `IDisposable`

- [ ] **Step 1: 创建 LoggingOptions.cs**

写入 `Luoli.Common/Logging/LoggingOptions.cs`：

```csharp
namespace Luoli.Common.Logging;

/// <summary>
/// 日志配置。
/// </summary>
public class LoggingOptions
{
    /// <summary>
    /// 本地日志目录，默认 "logs"。
    /// </summary>
    public string LogFolder { get; set; } = "logs";

    /// <summary>
    /// 日志文件保留天数，默认 30。
    /// </summary>
    public int RetentionDays { get; set; } = 30;

    /// <summary>
    /// Loki 推送地址。为 null 或空字符串时不发送 Loki。
    /// </summary>
    public string? LokiUrl { get; set; }
}
```

- [ ] **Step 2: 创建 LoggingExtensions.cs（Serilog 配置 + ILogger 扩展）**

写入 `Luoli.Common/Logging/LoggingExtensions.cs`：

```csharp
using Serilog;
using Serilog.Formatting.Compact;

namespace Luoli.Common.Logging;

/// <summary>
/// Serilog 配置与结构化日志扩展方法。
/// </summary>
public static class LoggingExtensions
{
    /// <summary>
    /// 配置 Luoli 日志：File Sink（必选）+ Loki Sink（可选）。
    /// </summary>
    public static LoggerConfiguration ConfigureLuoliLogging(
        this LoggerConfiguration config,
        LoggingOptions options,
        string appName)
    {
        config
            .Enrich.WithProperty("AppName", appName)
            .Enrich.FromLogContext()
            .WriteTo.File(
                new RenderedCompactJsonFormatter(),
                Path.Combine(options.LogFolder, "log-.txt"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: options.RetentionDays);

        if (!string.IsNullOrWhiteSpace(options.LokiUrl))
        {
            config.WriteTo.GrafanaLoki(options.LokiUrl);
        }

        return config;
    }

    /// <summary>
    /// 结构化日志（瞬时操作，无 CostTime）。
    /// </summary>
    public static void LogStructured(
        this ILogger logger,
        string content,
        object? input = null,
        object? output = null,
        [CallerFilePath] string sourceFile = "")
    {
        logger.Information(
            "{Content} {@Input} {@Output} {SourceFile}",
            content, input, output, sourceFile);
    }

    /// <summary>
    /// 开始一个带耗时的结构化日志操作。使用 using 包裹，结束时调用 Complete()。
    /// </summary>
    public static TimedOperation BeginTimed(
        this ILogger logger,
        string content,
        object? input = null,
        [CallerFilePath] string sourceFile = "")
    {
        return new TimedOperation(logger, content, input, sourceFile);
    }
}
```

- [ ] **Step 3: 创建 TimedOperation.cs**

写入 `Luoli.Common/Logging/TimedOperation.cs`：

```csharp
using Microsoft.Extensions.Logging;

namespace Luoli.Common.Logging;

/// <summary>
/// 带耗时的结构化日志追踪器。实现 IDisposable 以支持 using 语法。
/// 调用 Complete() 正常结束；Dispose 时未 Complete 则输出 Warning。
/// </summary>
public class TimedOperation : IDisposable
{
    private readonly ILogger _logger;
    private readonly string _content;
    private readonly object? _input;
    private readonly string _sourceFile;
    private readonly Stopwatch _sw;
    private bool _completed;

    public TimedOperation(ILogger logger, string content, object? input, string sourceFile)
    {
        _logger = logger;
        _content = content;
        _input = input;
        _sourceFile = sourceFile;
        _sw = Stopwatch.StartNew();
    }

    /// <summary>
    /// 标记操作完成，记录日志并输出结果和耗时。
    /// </summary>
    public void Complete(object? output = null)
    {
        if (_completed) return;
        _completed = true;
        _sw.Stop();
        _logger.LogInformation(
            "{Content} {@Input} {@Output} {CostTime} {SourceFile}",
            _content, _input, output, _sw.ElapsedMilliseconds, _sourceFile);
    }

    /// <summary>
    /// 释放时若未 Complete，以 Warning 级别记录未完成的操作。
    /// </summary>
    public void Dispose()
    {
        if (!_completed)
        {
            _sw.Stop();
            _logger.LogWarning(
                "{Content} {@Input} {CostTime} {SourceFile} - Operation incomplete (disposed without Complete)",
                _content, _input, _sw.ElapsedMilliseconds, _sourceFile);
        }
    }
}
```

- [ ] **Step 4: 编译验证**

```bash
dotnet build Luoli.Common/Luoli.Common.csproj
```

Expected: Build succeeded.

---

### Task 4: S3 对象存储（接口 + Options + 实现）

**Files:**
- Create: `Luoli.Common/Storage/S3Options.cs`
- Create: `Luoli.Common/Storage/IObjectStorage.cs`
- Create: `Luoli.Common/Storage/S3ObjectStorage.cs`

**Interfaces:**
- Consumes: 无内部依赖
- Produces:
  - `S3Options` DTO (Endpoint, AccessKey, SecretKey, Region, UseSsl)
  - `IObjectStorage` interface (UploadAsync, DownloadAsync, DeleteAsync, CopyAsync, MoveAsync, GetPresignedUrlAsync)
  - `S3ObjectStorage` implementation

- [ ] **Step 1: 创建 S3Options.cs**

写入 `Luoli.Common/Storage/S3Options.cs`：

```csharp
namespace Luoli.Common.Storage;

/// <summary>
/// S3 兼容对象存储配置。
/// </summary>
public class S3Options
{
    /// <summary>
    /// S3 兼容服务端点，如 http://minio:9000。
    /// </summary>
    public string Endpoint { get; set; } = "";

    /// <summary>
    /// Access Key。
    /// </summary>
    public string AccessKey { get; set; } = "";

    /// <summary>
    /// Secret Key。
    /// </summary>
    public string SecretKey { get; set; } = "";

    /// <summary>
    /// Region，默认 us-east-1。
    /// </summary>
    public string Region { get; set; } = "us-east-1";

    /// <summary>
    /// 是否使用 SSL，默认 false（自托管环境通常不使用）。
    /// </summary>
    public bool UseSsl { get; set; } = false;

    /// <summary>
    /// 强制 Path Style 访问（MinIO 等自托管服务需要）。
    /// </summary>
    public bool ForcePathStyle { get; set; } = true;
}
```

- [ ] **Step 2: 创建 IObjectStorage.cs**

写入 `Luoli.Common/Storage/IObjectStorage.cs`：

```csharp
namespace Luoli.Common.Storage;

/// <summary>
/// 对象存储抽象接口。支持上传、下载、删除、S3内部复制/移动、预签名URL。
/// </summary>
public interface IObjectStorage
{
    /// <summary>
    /// 上传对象到指定 bucket。
    /// </summary>
    Task UploadAsync(string bucket, string key, Stream stream, CancellationToken ct = default);

    /// <summary>
    /// 下载对象。调用方负责释放返回的 Stream。
    /// </summary>
    Task<Stream> DownloadAsync(string bucket, string key, CancellationToken ct = default);

    /// <summary>
    /// 删除对象。
    /// </summary>
    Task DeleteAsync(string bucket, string key, CancellationToken ct = default);

    /// <summary>
    /// S3 服务端复制（对象不经过本地）。
    /// </summary>
    Task CopyAsync(string sourceBucket, string sourceKey, string destBucket, string destKey, CancellationToken ct = default);

    /// <summary>
    /// S3 服务端移动（Copy + Delete）。
    /// </summary>
    Task MoveAsync(string sourceBucket, string sourceKey, string destBucket, string destKey, CancellationToken ct = default);

    /// <summary>
    /// 生成预签名 URL。
    /// </summary>
    Task<string> GetPresignedUrlAsync(string bucket, string key, TimeSpan expiry, CancellationToken ct = default);
}
```

- [ ] **Step 3: 创建 S3ObjectStorage.cs**

写入 `Luoli.Common/Storage/S3ObjectStorage.cs`：

```csharp
using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace Luoli.Common.Storage;

/// <summary>
/// 基于 AWSSDK.S3 的对象存储实现，兼容 MinIO / RustFS 等自托管 S3 服务。
/// </summary>
public class S3ObjectStorage : IObjectStorage
{
    private readonly IAmazonS3 _client;

    public S3ObjectStorage(S3Options options)
    {
        var config = new AmazonS3Config
        {
            ServiceURL = options.Endpoint,
            ForcePathStyle = options.ForcePathStyle,
            UseHttp = !options.UseSsl,
            RegionEndpoint = RegionEndpoint.GetBySystemName(options.Region),
            MaxErrorRetry = 3
        };
        var credentials = new BasicAWSCredentials(options.AccessKey, options.SecretKey);
        _client = new AmazonS3Client(credentials, config);
    }

    public async Task UploadAsync(string bucket, string key, Stream stream, CancellationToken ct = default)
    {
        await _client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucket,
            Key = key,
            InputStream = stream,
            AutoCloseStream = false
        }, ct);
    }

    public async Task<Stream> DownloadAsync(string bucket, string key, CancellationToken ct = default)
    {
        var response = await _client.GetObjectAsync(bucket, key, ct);
        return response.ResponseStream;
    }

    public async Task DeleteAsync(string bucket, string key, CancellationToken ct = default)
    {
        await _client.DeleteObjectAsync(bucket, key, ct);
    }

    public async Task CopyAsync(string sourceBucket, string sourceKey, string destBucket, string destKey, CancellationToken ct = default)
    {
        await _client.CopyObjectAsync(sourceBucket, sourceKey, destBucket, destKey, ct);
    }

    public async Task MoveAsync(string sourceBucket, string sourceKey, string destBucket, string destKey, CancellationToken ct = default)
    {
        await CopyAsync(sourceBucket, sourceKey, destBucket, destKey, ct);
        await DeleteAsync(sourceBucket, sourceKey, ct);
    }

    public async Task<string> GetPresignedUrlAsync(string bucket, string key, TimeSpan expiry, CancellationToken ct = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = bucket,
            Key = key,
            Expires = DateTime.UtcNow.Add(expiry),
            Verb = HttpVerb.GET
        };
        return await Task.FromResult(_client.GetPreSignedURL(request));
    }
}
```

- [ ] **Step 4: 编译验证**

```bash
dotnet build Luoli.Common/Luoli.Common.csproj
```

Expected: Build succeeded.

---

### Task 5: FluentValidation 注册扩展

**Files:**
- Create: `Luoli.Common/Validation/ValidationExtensions.cs`

**Interfaces:**
- Consumes: `Luoli.Common.Models`（同程序集）
- Produces: `IServiceCollection.AddLuoliFluentValidation()` — 扫描入口程序集注册所有 Validator

- [ ] **Step 1: 创建 ValidationExtensions.cs**

写入 `Luoli.Common/Validation/ValidationExtensions.cs`：

```csharp
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Luoli.Common.Validation;

/// <summary>
/// FluentValidation 注册扩展。
/// </summary>
public static class ValidationExtensions
{
    /// <summary>
    /// 从入口程序集扫描并注册所有 IValidator&lt;T&gt; 实现。
    /// </summary>
    public static IServiceCollection AddLuoliFluentValidation(this IServiceCollection services)
    {
        var entryAssembly = System.Reflection.Assembly.GetEntryAssembly();
        if (entryAssembly != null)
        {
            services.AddValidatorsFromAssembly(entryAssembly);
        }

        return services;
    }
}
```

- [ ] **Step 2: 编译验证**

```bash
dotnet build Luoli.Common/Luoli.Common.csproj
```

Expected: Build succeeded.

---

### Task 6: MediatR 注册扩展

**Files:**
- Create: `Luoli.Common/Mediator/MediatorExtensions.cs`

**Interfaces:**
- Consumes: 无内部依赖
- Produces: `IServiceCollection.AddLuoliMediatR()` — 扫描入口程序集注册所有 Handler

- [ ] **Step 1: 创建 MediatorExtensions.cs**

写入 `Luoli.Common/Mediator/MediatorExtensions.cs`：

```csharp
using Microsoft.Extensions.DependencyInjection;

namespace Luoli.Common.Mediator;

/// <summary>
/// MediatR 注册扩展。
/// </summary>
public static class MediatorExtensions
{
    /// <summary>
    /// 从入口程序集扫描并注册所有 IRequestHandler 实现。
    /// </summary>
    public static IServiceCollection AddLuoliMediatR(this IServiceCollection services)
    {
        var entryAssembly = System.Reflection.Assembly.GetEntryAssembly();
        if (entryAssembly != null)
        {
            services.AddMediatR(cfg =>
                cfg.RegisterServicesFromAssembly(entryAssembly));
        }

        return services;
    }
}
```

- [ ] **Step 2: 编译验证**

```bash
dotnet build Luoli.Common/Luoli.Common.csproj
```

Expected: Build succeeded.

---

### Task 7: Prometheus Metrics 注册扩展

**Files:**
- Create: `Luoli.Common/Metrics/MetricsExtensions.cs`

**Interfaces:**
- Consumes: `Luoli.Common.Models.LuoliCommonOptions`（用于 AppName）
- Produces:
  - `IServiceCollection.AddLuoliMetrics(appName)` — 注册指标采集与 /metrics 端点
  - Runtime 指标：process_cpu, process_memory_mb, process_thread_count, gc_collection_count
  - HTTP 指标通过 prometheus-net 自带中间件

- [ ] **Step 1: 创建 MetricsExtensions.cs**

写入 `Luoli.Common/Metrics/MetricsExtensions.cs`：

```csharp
using Microsoft.Extensions.DependencyInjection;
using Prometheus;

namespace Luoli.Common.Metrics;

/// <summary>
/// Prometheus Metrics 注册与 Runtime 指标采集扩展。
/// </summary>
public static class MetricsExtensions
{
    private static readonly Gauge CpuUsage = MetricsFactory
        .CreateGauge("process_cpu_usage_percent", "Process CPU usage percentage.");

    private static readonly Gauge MemoryMb = MetricsFactory
        .CreateGauge("process_memory_mb", "Process memory in MB.");

    private static readonly Gauge ThreadCount = MetricsFactory
        .CreateGauge("process_thread_count", "Process thread count.");

    private static readonly Counter GcCount = MetricsFactory
        .CreateCounter("gc_collection_count", "GC collection count per generation.",
            new CounterConfiguration
            {
                LabelNames = ["generation"]
            });

    private static readonly Counter ExceptionsTotal = MetricsFactory
        .CreateCounter("exceptions_total", "Total exception count.",
            new CounterConfiguration
            {
                LabelNames = ["error_code", "exception_type"]
            });

    private static Timer? _timer;

    /// <summary>
    /// 注册 Prometheus metrics 并启动 Runtime 指标采集。
    /// </summary>
    public static IServiceCollection AddLuoliMetrics(this IServiceCollection services, string appName)
    {
        // 确保 Metrics.DefaultRegistry 上的静态指标已注册
        MetricsRegistry.DefaultRegistry.SetStaticLabels(new Dictionary<string, string>
        {
            ["app"] = appName
        });

        // 定时采集 Runtime 指标
        var process = Process.GetCurrentProcess();
        _timer = new Timer(_ =>
        {
            try
            {
                process.Refresh();
                CpuUsage.Set(GetCpuUsage(process));
                MemoryMb.Set(process.WorkingSet64 / 1024.0 / 1024.0);
                ThreadCount.Set(process.Threads.Count);

                for (int gen = 0; gen <= GC.MaxGeneration; gen++)
                {
                    var count = GC.CollectionCount(gen);
                    var current = GcCount.WithLabels(gen.ToString());
                    current.IncTo(count);
                }
            }
            catch
            {
                // 采集失败不抛异常
            }
        }, null, TimeSpan.Zero, TimeSpan.FromSeconds(15));

        return services;
    }

    /// <summary>
    /// 递增异常计数器。
    /// </summary>
    public static void IncrementExceptions(int errorCode, string exceptionType)
    {
        ExceptionsTotal.WithLabels(errorCode.ToString(), exceptionType).Inc();
    }

    private static double GetCpuUsage(Process process)
    {
        // 简化 CPU 计算：基于 TotalProcessorTime 差值
        var startTime = DateTime.UtcNow;
        var startCpu = process.TotalProcessorTime;
        Thread.Sleep(100);
        process.Refresh();
        var endTime = DateTime.UtcNow;
        var endCpu = process.TotalProcessorTime;

        var cpuUsedMs = (endCpu - startCpu).TotalMilliseconds;
        var elapsedMs = (endTime - startTime).TotalMilliseconds;
        var cpuUsage = cpuUsedMs / (Environment.ProcessorCount * elapsedMs) * 100;

        return Math.Round(cpuUsage, 2);
    }

    /// <summary>
    /// 指标工厂，确保 Counter/Gauge 不重复注册。
    /// </summary>
    private static class MetricsFactory
    {
        public static Gauge CreateGauge(string name, string help)
        {
            try { return Metrics.CreateGauge(name, help); }
            catch { return Metrics.WithLabels().CreateGauge(name, help); }
        }

        public static Counter CreateCounter(string name, string help, CounterConfiguration? config = null)
        {
            try { return Metrics.CreateCounter(name, help, config ?? new CounterConfiguration()); }
            catch { return Metrics.WithLabels().CreateCounter(name, help, config ?? new CounterConfiguration()); }
        }
    }
}
```

- [ ] **Step 2: 编译验证**

```bash
dotnet build Luoli.Common/Luoli.Common.csproj
```

Expected: Build succeeded.

---

### Task 8: 全局异常处理中间件

**Files:**
- Create: `Luoli.Common/Middleware/ExceptionMiddleware.cs`

**Interfaces:**
- Consumes: `Luoli.Common.Models.ApiResponse`, `Luoli.Common.Models.ErrorCodes`, `Luoli.Common.Models.BusinessException`, `Luoli.Common.Metrics.MetricsExtensions`
- Produces: `ExceptionMiddleware` — ASP.NET Core 中间件，捕获异常并返回标准 ApiResponse

- [ ] **Step 1: 创建 ExceptionMiddleware.cs**

写入 `Luoli.Common/Middleware/ExceptionMiddleware.cs`：

```csharp
using System.Text;
using FluentValidation;
using Luoli.Common.Metrics;
using Luoli.Common.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Luoli.Common.Middleware;

/// <summary>
/// 全局异常处理中间件。捕获所有未处理异常，转换为标准 ApiResponse 格式。
/// </summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var response = context.Response;
        response.ContentType = "application/json; charset=utf-8";

        var (statusCode, apiResponse) = exception switch
        {
            BusinessException be => HandleBusinessException(be),
            ValidationException ve => HandleValidationException(ve),
            _ => HandleUnknownException(context, exception)
        };

        response.StatusCode = statusCode;

        var json = JsonSerializer.Serialize(apiResponse, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await response.WriteAsync(json);
    }

    private (int statusCode, ApiResponse apiResponse) HandleBusinessException(BusinessException ex)
    {
        _logger.LogWarning(ex, "Business exception: {ErrorCode} - {Message}", ex.ErrorCode, ex.Message);
        MetricsExtensions.IncrementExceptions(ex.ErrorCode, ex.GetType().Name);

        return (StatusCodes.Status400BadRequest, ApiResponse.Fail(ex.ErrorCode, ex.Message));
    }

    private (int statusCode, ApiResponse apiResponse) HandleValidationException(ValidationException ex)
    {
        var msg = ex.Errors.Any()
            ? string.Join("; ", ex.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}"))
            : ex.Message;

        _logger.LogWarning(ex, "Validation exception: {Message}", msg);
        MetricsExtensions.IncrementExceptions(ErrorCodes.ValidationError, ex.GetType().Name);

        return (StatusCodes.Status400BadRequest, ApiResponse.Fail(ErrorCodes.ValidationError, msg));
    }

    private (int statusCode, ApiResponse apiResponse) HandleUnknownException(HttpContext context, Exception ex)
    {
        var dump = new
        {
            TraceId = context.TraceIdentifier,
            RequestPath = $"{context.Request.Method} {context.Request.Path}",
            Headers = context.Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
            Exception = ex.GetType().FullName,
            ex.Message,
            ex.StackTrace,
            InnerException = ex.InnerException?.ToString()
        };

        _logger.LogError(ex, "Unhandled exception: {@ExceptionDump}", dump);
        MetricsExtensions.IncrementExceptions(ErrorCodes.InternalError, ex.GetType().Name);

        return (StatusCodes.Status500InternalServerError,
            ApiResponse.Fail(ErrorCodes.InternalError, "Internal Server Error"));
    }
}
```

- [ ] **Step 2: 编译验证**

```bash
dotnet build Luoli.Common/Luoli.Common.csproj
```

Expected: Build succeeded.

---

### Task 9: API 响应自动包装 Filter

**Files:**
- Create: `Luoli.Common/Middleware/ApiResponseFilter.cs`

**Interfaces:**
- Consumes: `Luoli.Common.Models.ApiResponse`, `Luoli.Common.Models.ApiListResponse`
- Produces: `ApiResponseFilter` — IAsyncResultFilter，自动包装 Controller 返回值为 ApiResponse

- [ ] **Step 1: 创建 ApiResponseFilter.cs**

写入 `Luoli.Common/Middleware/ApiResponseFilter.cs`：

```csharp
using Luoli.Common.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Luoli.Common.Middleware;

/// <summary>
/// 自动将 Controller 返回值包装为 ApiResponse 的 Action Filter。
/// 已包装为 ApiResponse 的返回值不重复包装。
/// </summary>
public class ApiResponseFilter : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ObjectResult objectResult)
        {
            var value = objectResult.Value;

            // 已经是 ApiResponse 则不重复包装
            if (value is ApiResponse)
            {
                await next();
                return;
            }

            // 已经是 ApiListResponse 则不重复包装
            if (IsApiListResponse(value))
            {
                await next();
                return;
            }

            // 自动包装
            var wrapped = WrapSuccess(value);
            objectResult.Value = wrapped;
            objectResult.StatusCode = objectResult.StatusCode ?? 200;
        }
        else if (context.Result is EmptyResult or StatusCodeResult or NoContentResult)
        {
            // 空响应也包装
            var objectResult2 = new ObjectResult(ApiResponse.Success())
            {
                StatusCode = context.Result is StatusCodeResult scr ? scr.StatusCode : 200
            };
            context.Result = objectResult2;
        }

        await next();
    }

    private static ApiResponse WrapSuccess(object? value)
    {
        if (value == null)
        {
            return ApiResponse.Success();
        }

        var type = value.GetType();
        if (type.IsGenericType)
        {
            var genericDef = type.GetGenericTypeDefinition();
            if (genericDef == typeof(List<>) || genericDef == typeof(IList<>) || genericDef == typeof(IEnumerable<>))
            {
                // 列表类型用反射构造 ApiListResponse<T>
                return WrapListResponse(type, value);
            }
        }

        // 普通对象：用反射构造 ApiResponse<T>
        var responseType = typeof(ApiResponse<>).MakeGenericType(type);
        var method = responseType.GetMethod("Success", [type, typeof(string)]);
        return (ApiResponse)method!.Invoke(null, [value, "Success"])!;
    }

    private static ApiResponse WrapListResponse(Type type, object value)
    {
        var itemType = type.GetGenericArguments()[0];
        var responseType = typeof(ApiListResponse<>).MakeGenericType(itemType);

        // 获取 Count
        var count = 0;
        var countProp = type.GetProperty("Count");
        if (countProp != null)
        {
            count = (int)countProp.GetValue(value)!;
        }

        var listValue = value;
        // 如果是 IEnumerable<T> 但不是 List<T>，转为 List<T>
        var listType = typeof(List<>).MakeGenericType(itemType);
        if (!listType.IsAssignableFrom(type))
        {
            var toListMethod = typeof(Enumerable).GetMethod("ToList")!.MakeGenericMethod(itemType);
            listValue = toListMethod.Invoke(null, [value]);
        }

        var method = responseType.GetMethod("Success", [listType, typeof(int), typeof(string)]);
        return (ApiResponse)method!.Invoke(null, [listValue, count, "Success"])!;
    }

    private static bool IsApiListResponse(object? value)
    {
        if (value == null) return false;
        var type = value.GetType();
        while (type != null)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ApiListResponse<>))
                return true;
            type = type.BaseType;
        }
        return false;
    }
}
```

- [ ] **Step 2: 编译验证**

```bash
dotnet build Luoli.Common/Luoli.Common.csproj
```

Expected: Build succeeded.

---

### Task 10: 主入口扩展方法（AddLuoliCommon + UseLuoliCommon）

**Files:**
- Create: `Luoli.Common/Middleware/LuoliCommonExtensions.cs`

**Interfaces:**
- Consumes: All previous modules
- Produces:
  - `WebApplicationBuilder.AddLuoliCommon(Action<LuoliCommonOptions>)` — 一键注册所有能力
  - `WebApplication.UseLuoliCommon()` — 注册中间件管线

- [ ] **Step 1: 创建 LuoliCommonExtensions.cs**

写入 `Luoli.Common/Middleware/LuoliCommonExtensions.cs`：

```csharp
using Luoli.Common.Logging;
using Luoli.Common.Mediator;
using Luoli.Common.Metrics;
using Luoli.Common.Models;
using Luoli.Common.Storage;
using Luoli.Common.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Prometheus;
using Serilog;

namespace Luoli.Common.Middleware;

/// <summary>
/// Luoli.Common 主入口扩展方法。
/// </summary>
public static class LuoliCommonExtensions
{
    /// <summary>
    /// 一键注册所有 Luoli 基础能力：日志、校验、MediatR、Metrics、异常处理、S3。
    /// </summary>
    public static WebApplicationBuilder AddLuoliCommon(
        this WebApplicationBuilder builder,
        Action<LuoliCommonOptions> configure)
    {
        var options = new LuoliCommonOptions();
        configure(options);

        // 1. 结构化日志
        if (options.Logging != null)
        {
            builder.Host.UseSerilog((ctx, lc) =>
                lc.ConfigureLuoliLogging(options.Logging, options.AppName));
        }

        // 2. FluentValidation
        builder.Services.AddLuoliFluentValidation();

        // 3. MediatR
        builder.Services.AddLuoliMediatR();

        // 4. Prometheus Metrics + Runtime 指标
        builder.Services.AddLuoliMetrics(options.AppName);

        // 5. ApiResponseFilter（全局 Action Filter）
        builder.Services.AddControllers(cfg =>
        {
            cfg.Filters.Add<ApiResponseFilter>();
        });

        // 6. S3 对象存储（可选）
        if (options.S3 != null)
        {
            builder.Services.AddSingleton<IObjectStorage>(_ =>
                new S3ObjectStorage(options.S3));
        }

        // 7. 保存 Options 到 DI
        builder.Services.AddSingleton(options);

        return builder;
    }

    /// <summary>
    /// 注册 Luoli.Common 中间件管线：异常处理、Metrics 端点、Prometheus HTTP 指标。
    /// </summary>
    public static WebApplication UseLuoliCommon(this WebApplication app)
    {
        // 全局异常处理中间件（优先级最高）
        app.UseMiddleware<ExceptionMiddleware>();

        // Prometheus HTTP 请求指标采集
        app.UseHttpMetrics();

        // /metrics 端点
        app.MapMetrics();

        return app;
    }
}
```

- [ ] **Step 2: 编译验证**

```bash
dotnet build Luoli.Common/Luoli.Common.csproj
```

Expected: Build succeeded.

---

### Task 11: 文档（README + CLAUDE.md）

**Files:**
- Create: `README.md`
- Create: `CLAUDE.md`

**Interfaces:**
- Consumes: 全部已完成模块
- Produces: 项目文档

- [ ] **Step 1: 创建 README.md**

写入 `README.md`：

```markdown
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
```

- [ ] **Step 2: 创建 CLAUDE.md**

写入 `CLAUDE.md`：

```markdown
# Luoli.Common

> .NET 10 通用基础类库 — 为所有业务项目提供统一基础设施。

## 项目职责

- 提供结构化日志（Serilog + File + 可选 Loki）
- 提供 FluentValidation / MediatR 自动注册
- 提供全局异常处理中间件（统一 errorCode 分段）
- 提供标准 API 响应模型 + 自动包装 Filter
- 提供 Prometheus Runtime 指标 + /metrics 端点
- 提供 S3 对象存储抽象（IObjectStorage），兼容 MinIO/RustFS

## 技术栈

- .NET 10
- Serilog.AspNetCore / Serilog.Sinks.File / Serilog.Sinks.Grafana.Loki
- FluentValidation.AspNetCore
- MediatR 12
- prometheus-net.AspNetCore
- AWSSDK.S3

## 目录结构

```
Luoli.Common/
├── Models/            # ErrorCode, ApiResponse, BusinessException, Options
├── Logging/           # LoggingOptions, LoggerExtensions, TimedOperation
├── Validation/        # FluentValidation 注册扩展
├── Mediator/          # MediatR 注册扩展
├── Middleware/        # ExceptionMiddleware, ApiResponseFilter, LuoliCommonExtensions
├── Metrics/           # Prometheus Runtime 指标
└── Storage/           # IObjectStorage, S3ObjectStorage, S3Options
```

## 关键约定

- Error code 分段：4000-8999 为业务项目自定义范围
- LokiUrl 为空时自动跳过 Loki Sink
- S3Options 为 null 时不注册 IObjectStorage
- Controller 返回 DTO 即可，ApiResponseFilter 自动包装
- 业务异常使用 `BusinessException(errorCode, message)` 抛出
- Metrics 指标不加前缀，由 app 标签区分
```

- [ ] **Step 3: 最终编译验证**

```bash
dotnet build Luoli.Common/Luoli.Common.csproj
```

Expected: Build succeeded, 零 Warning, 零 Error.

---

### 最终验收

- [ ] 编译成功 (`dotnet build` 零错误零警告)
- [ ] 所有预期的 public API 可访问（Models、Logging、Storage、Middleware、Metrics、Validation、Mediator）
- [ ] README.md + CLAUDE.md 已编写
- [ ] `AddLuoliCommon` + `UseLuoliCommon` 可被消费方正常调用
