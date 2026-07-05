using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Luoli.Common.Validation;

/// <summary>
/// FluentValidation 注册扩展。
/// </summary>
public static class ValidationExtensions
{
    /// <summary>
    /// 从入口程序集扫描并注册所有 IValidator&lt;T&gt; 实现。
    /// </summary>
    public static IServiceCollection AddLuoliFluentValidation(this IServiceCollection services)
    {
        var entryAssembly = System.Reflection.Assembly.GetEntryAssembly();
        if (entryAssembly != null)
        {
            services.AddValidatorsFromAssembly(entryAssembly);
        }

        return services;
    }
}
