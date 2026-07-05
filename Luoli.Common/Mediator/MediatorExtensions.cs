using Microsoft.Extensions.DependencyInjection;

namespace Luoli.Common.Mediator;

/// <summary>
/// MediatR 注册扩展。
/// </summary>
public static class MediatorExtensions
{
    /// <summary>
    /// 从入口程序集扫描并注册所有 IRequestHandler 实现。
    /// </summary>
    public static IServiceCollection AddLuoliMediatR(this IServiceCollection services)
    {
        var entryAssembly = System.Reflection.Assembly.GetEntryAssembly();
        if (entryAssembly != null)
        {
            services.AddMediatR(cfg =>
                cfg.RegisterServicesFromAssembly(entryAssembly));
        }

        return services;
    }
}
