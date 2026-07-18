using Luoli.Common.Logging;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

namespace Luoli.Common.AOP;

/// <summary>
/// Polly 重试执行器，带结构化日志。
/// </summary>
public class RetryExecutor
{
    private readonly ILogger _logger;
    private readonly ResiliencePipeline _pipeline;

    /// <summary>
    /// 默认 3 次重试，延迟 [1s, 3s, 9s]。
    /// </summary>
    public RetryExecutor(ILogger logger) : this(logger, [1, 3, 9]) { }

    /// <summary>
    /// 自定义延迟序列（秒）。
    /// </summary>
    public RetryExecutor(ILogger logger, double[] delaysSec)
    {
        _logger = logger;

        var delays = delaysSec.Select(d => TimeSpan.FromSeconds(d)).ToArray();

        _pipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = delays.Length,
                DelayGenerator = args =>
                {
                    var idx = args.AttemptNumber;
                    return idx < delays.Length
                        ? new ValueTask<TimeSpan?>(delays[idx])
                        : new ValueTask<TimeSpan?>((TimeSpan?)delays[^1]);
                },
                ShouldHandle = new PredicateBuilder().Handle<Exception>(),
                OnRetry = args =>
                {
                    _logger.LogWarning(
                        "Retry attempt {Attempt}, retrying in {DelayMs}ms | {Event} {@Input}",
                        args.AttemptNumber + 1,
                        args.RetryDelay.TotalMilliseconds,
                        "retry",
                        new { args.Outcome.Exception?.Message });
                    return ValueTask.CompletedTask;
                }
            })
            .Build();
    }

    /// <summary>
    /// 执行带重试的异步操作。
    /// </summary>
    public async Task<T> ExecuteAsync<T>(
        string @event,
        string content,
        Func<CancellationToken, Task<T>> action,
        object? input = null,
        string context = "",
        CancellationToken ct = default)
    {
        try
        {
            using var op = _logger.BeginTimed(@event, content, input, context);
            var result = await _pipeline.ExecuteAsync(
                async token => await action(token), ct);
            op.Complete(result);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "All retries exhausted | {Event} {Content} {@Input}",
                @event, content, input);
            throw;
        }
    }

    /// <summary>
    /// 执行带重试的异步操作（无返回值）。
    /// </summary>
    public async Task ExecuteAsync(
        string @event,
        string content,
        Func<CancellationToken, Task> action,
        object? input = null,
        string context = "",
        CancellationToken ct = default)
    {
        await ExecuteAsync(@event, content, async token =>
        {
            await action(token);
            return true;
        }, input, context, ct);
    }
}
