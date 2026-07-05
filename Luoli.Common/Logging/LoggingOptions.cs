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
