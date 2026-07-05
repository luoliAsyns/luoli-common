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
    public static void LogStructured(
        this ILogger logger,
        string content,
        object? input = null,
        object? output = null,
        [CallerFilePath] string sourceFile = "")
    {
        logger.LogInformation(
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
