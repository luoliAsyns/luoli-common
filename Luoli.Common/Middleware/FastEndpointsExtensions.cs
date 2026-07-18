using FastEndpoints;
using Luoli.Common.Models;
using Microsoft.AspNetCore.Builder;

namespace Luoli.Common.Middleware;

/// <summary>
/// FastEndpoints 集成扩展：校验错误统一包装为 ApiResponse 格式。
/// </summary>
public static class FastEndpointsExtensions
{
    /// <summary>
    /// 注册 FastEndpoints 并配置错误响应为 ApiResponse 格式。
    /// </summary>
    public static void UseLuoliFastEndpoints(this WebApplication app)
    {
        app.UseFastEndpoints(c =>
        {
            c.Errors.ResponseBuilder = (failures, ctx, statusCode) =>
            {
                var msg = failures.Any()
                    ? string.Join("; ", failures.Select(f => $"{f.PropertyName}: {f.ErrorMessage}"))
                    : "Validation Error";
                return ApiResponse.Fail(ErrorCodes.ValidationError, msg);
            };
        });
    }
}
