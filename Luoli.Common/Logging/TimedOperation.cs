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
