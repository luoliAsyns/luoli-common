# Luoli.Common

> .NET 10 通用基础类库 — 为所有业务项目提供统一基础设施。

## 项目职责

- 提供结构化日志（Serilog + File + 可选 Loki）
- 提供 FluentValidation / MediatR 自动注册
- 提供 FastEndpoints 统一版本依赖
- 提供全局异常处理中间件 → ApiResponse 格式
- 提供 TraceId 中间件（自动生成/透传 X-Trace-Id）
- 提供标准 ApiResponse<T> 响应模型 + FastEndpoints 校验错误适配
- 提供 Prometheus Runtime 指标 + /metrics 端点
- 提供 S3 对象存储抽象（IObjectStorage），兼容 MinIO/RustFS

## 技术栈

- .NET 10
- Serilog.AspNetCore / Serilog.Sinks.File / Serilog.Sinks.Grafana.Loki
- FluentValidation.AspNetCore
- MediatR 12
- FastEndpoints 5
- prometheus-net.AspNetCore
- AWSSDK.S3

## 目录结构

```
Luoli.Common/
├── Models/            # ErrorCode, ApiResponse<T>, BusinessException, Options
├── Logging/           # LoggingOptions, LoggingExtensions, TimedOperation
├── Validation/        # FluentValidation 注册扩展
├── Mediator/          # MediatR 注册扩展
├── Middleware/        # ExceptionMiddleware, TraceIdMiddleware, FastEndpointsExtensions, LuoliCommonExtensions
├── Metrics/           # Prometheus Runtime 指标
└── Storage/           # IObjectStorage, S3ObjectStorage, S3Options

Demo.Host/             # Demo WebAPI，FastEndpoints + Common
Luoli.Common.Tests/    # 单元测试 (xUnit)
```

## 关键约定

- 响应格式：统一使用 ApiResponse<T>（ok / msg / errorCode / data）
- FastEndpoints 校验错误通过 Errors.ResponseBuilder 自动适配为 ApiResponse
- Error code 分段：4000-8999 为业务项目自定义范围
- LokiUrl 为空时自动跳过 Loki Sink
- S3Options 为 null 时不注册 IObjectStorage
- 业务异常使用 `BusinessException(errorCode, message)` 抛出
- TraceId 中间件在管线最外层，确保最早设置 X-Trace-Id
- FastEndpoints 在 Common 中声明版本依赖，业务项目引用 Common 后可直接使用
- Metrics 指标不加前缀，由 app 标签区分
