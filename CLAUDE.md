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
├── Models/            # ErrorCode, ApiResponse, ApiListResponse, BusinessException, LuoliCommonOptions
├── Logging/           # LoggingOptions, LoggingExtensions, TimedOperation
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
