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
        Action<Options> configure)
    {
        var options = new Options();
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
    /// 注册 Luoli.Common 中间件管线：TraceId、异常处理、Metrics 端点、Prometheus HTTP 指标。
    /// </summary>
    public static WebApplication UseLuoliCommon(this WebApplication app)
    {
        // TraceId 中间件（最外层，确保最早设置 TraceId）
        app.UseMiddleware<TraceIdMiddleware>();

        // 全局异常处理中间件
        app.UseMiddleware<ExceptionMiddleware>();

        // Prometheus HTTP 请求指标采集
        app.UseHttpMetrics();

        // /metrics 端点
        app.MapMetrics();

        return app;
    }
}
