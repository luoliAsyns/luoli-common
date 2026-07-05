using Microsoft.Extensions.DependencyInjection;
using Prometheus;
using PromMetrics = Prometheus.Metrics;

namespace Luoli.Common.Metrics;

/// <summary>
/// Prometheus Metrics 注册与 Runtime 指标采集扩展。
/// </summary>
public static class MetricsExtensions
{
    private static readonly Gauge CpuUsage = PromMetrics
        .CreateGauge("process_cpu_usage_percent", "Process CPU usage percentage.");

    private static readonly Gauge MemoryMb = PromMetrics
        .CreateGauge("process_memory_mb", "Process memory in MB.");

    private static readonly Gauge ThreadCount = PromMetrics
        .CreateGauge("process_thread_count", "Process thread count.");

    private static readonly Counter GcCount = PromMetrics
        .CreateCounter("gc_collection_count", "GC collection count per generation.",
            new CounterConfiguration
            {
                LabelNames = ["generation"]
            });

    private static readonly Counter ExceptionsTotal = PromMetrics
        .CreateCounter("exceptions_total", "Total exception count.",
            new CounterConfiguration
            {
                LabelNames = ["error_code", "exception_type"]
            });

    private static Timer? _timer;
    private static readonly Process _process = Process.GetCurrentProcess();
    private static DateTime _lastCpuTime = DateTime.UtcNow;
    private static TimeSpan _lastTotalProcessorTime = TimeSpan.Zero;

    /// <summary>
    /// 注册 Prometheus metrics 并启动 Runtime 指标采集。
    /// </summary>
    public static IServiceCollection AddLuoliMetrics(this IServiceCollection services, string appName)
    {
        PromMetrics.DefaultRegistry.SetStaticLabels(new Dictionary<string, string>
        {
            ["app"] = appName
        });

        _process.Refresh();
        _lastTotalProcessorTime = _process.TotalProcessorTime;

        _timer = new Timer(_ =>
        {
            try
            {
                _process.Refresh();
                var currentCpuTime = DateTime.UtcNow;
                var currentProcessorTime = _process.TotalProcessorTime;

                var cpuUsedMs = (currentProcessorTime - _lastTotalProcessorTime).TotalMilliseconds;
                var elapsedMs = (currentCpuTime - _lastCpuTime).TotalMilliseconds;

                if (elapsedMs > 0)
                {
                    var cpuUsage = cpuUsedMs / (Environment.ProcessorCount * elapsedMs) * 100;
                    CpuUsage.Set(Math.Round(cpuUsage, 2));
                }

                _lastCpuTime = currentCpuTime;
                _lastTotalProcessorTime = currentProcessorTime;

                MemoryMb.Set(_process.WorkingSet64 / 1024.0 / 1024.0);
                ThreadCount.Set(_process.Threads.Count);

                for (int gen = 0; gen <= GC.MaxGeneration; gen++)
                {
                    var count = GC.CollectionCount(gen);
                    GcCount.WithLabels(gen.ToString()).IncTo(count);
                }
            }
            catch
            {
                // 采集失败不抛异常
            }
        }, null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15));

        return services;
    }

    /// <summary>
    /// 递增异常计数器。
    /// </summary>
    public static void IncrementExceptions(int errorCode, string exceptionType)
    {
        ExceptionsTotal.WithLabels(errorCode.ToString(), exceptionType).Inc();
    }
}
