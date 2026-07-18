using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Formatting.Compact;
using Serilog.Sinks.Grafana.Loki;
using ILogger = Microsoft.Extensions.Logging.ILogger;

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
    /// <param name="logger"></param>
    /// <param name="event">事件标识，如 "UserLogin"、"OrderCreated"</param>
    /// <param name="content">日志内容描述</param>
    /// <param name="input">输入参数</param>
    /// <param name="output">输出结果</param>
    /// <param name="context">上下文信息</param>
    /// <param name="sourceFile"></param>
    public static void LogStructured(
        this ILogger logger,
        string @event,
        string content,
        object? input = null,
        object? output = null,
        string context = "",
        [CallerFilePath] string sourceFile = "")
    {
        logger.LogInformation(
            "{Event} {Content} {@Input} {@Output} {Context} {SourceFile}",
            @event, content, input, output, context, sourceFile);
    }

    /// <summary>
    /// 开始一个带耗时的结构化日志操作。使用 using 包裹，结束时调用 Complete()。
    /// </summary>
    /// <param name="logger"></param>
    /// <param name="event">事件标识，如 "UserLogin"、"OrderCreated"</param>
    /// <param name="content">日志内容描述</param>
    /// <param name="input">输入参数</param>
    /// <param name="context">上下文信息</param>
    /// <param name="sourceFile"></param>
    public static TimedOperation BeginTimed(
        this ILogger logger,
        string @event,
        string content,
        object? input = null,
        string context = "",
        [CallerFilePath] string sourceFile = "")
    {
        return new TimedOperation(logger, @event, content, input, context, sourceFile);
    }
}
