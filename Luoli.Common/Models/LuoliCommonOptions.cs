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
    /// 日志配置。为 null 时仅使用控制台日志。
    /// </summary>
    public LoggingOptions? Logging { get; set; }

    /// <summary>
    /// S3 对象存储配置。为 null 时不注册 IObjectStorage。
    /// </summary>
    public S3Options? S3 { get; set; }
}
