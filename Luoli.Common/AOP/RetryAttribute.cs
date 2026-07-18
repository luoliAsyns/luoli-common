namespace Luoli.Common.AOP;

/// <summary>
/// 重试策略配置。默认 3 次重试，延迟 [1s, 3s, 9s]。
/// 自定义示例：[Retry(0.1, 0.5, 0.8)] 表示重试 3 次，每次延迟分别为 100ms, 500ms, 800ms。
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public class RetryAttribute : Attribute
{
    /// <summary>
    /// 每次重试前的延迟（秒），列表长度 = 重试次数。
    /// </summary>
    public double[] Delays { get; }

    /// <summary>
    /// 默认：3 次重试，延迟 1s / 3s / 9s
    /// </summary>
    public RetryAttribute() : this(1, 3, 9) { }

    /// <summary>
    /// 自定义延迟序列。
    /// </summary>
    public RetryAttribute(params double[] delays)
    {
        Delays = delays.Length > 0 ? delays : [1, 3, 9];
    }
}
