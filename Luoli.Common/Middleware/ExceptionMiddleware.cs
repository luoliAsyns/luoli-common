using FluentValidation;
using Luoli.Common.Metrics;
using Luoli.Common.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Luoli.Common.Middleware;

/// <summary>
/// 全局异常处理中间件。捕获所有未处理异常，转换为标准 ApiResponse 格式。
/// </summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var response = context.Response;
        response.ContentType = "application/json; charset=utf-8";

        var (statusCode, apiResponse) = exception switch
        {
            BusinessException be => HandleBusinessException(be),
            ValidationException ve => HandleValidationException(ve),
            _ => HandleUnknownException(context, exception)
        };

        response.StatusCode = statusCode;

        var json = JsonSerializer.Serialize(apiResponse, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await response.WriteAsync(json);
    }

    private (int statusCode, ApiResponse apiResponse) HandleBusinessException(BusinessException ex)
    {
        _logger.LogWarning(ex, "Business exception: {ErrorCode} - {Message}", ex.ErrorCode, ex.Message);
        MetricsExtensions.IncrementExceptions(ex.ErrorCode, ex.GetType().Name);

        return (StatusCodes.Status400BadRequest, ApiResponse.Fail(ex.ErrorCode, ex.Message));
    }

    private (int statusCode, ApiResponse apiResponse) HandleValidationException(ValidationException ex)
    {
        var msg = ex.Errors.Any()
            ? string.Join("; ", ex.Errors.Select(e => $"{e.PropertyName}: {e.ErrorMessage}"))
            : ex.Message;

        _logger.LogWarning(ex, "Validation exception: {Message}", msg);
        MetricsExtensions.IncrementExceptions(ErrorCodes.ValidationError, ex.GetType().Name);

        return (StatusCodes.Status400BadRequest, ApiResponse.Fail(ErrorCodes.ValidationError, msg));
    }

    private (int statusCode, ApiResponse apiResponse) HandleUnknownException(HttpContext context, Exception ex)
    {
        var dump = new
        {
            TraceId = context.TraceIdentifier,
            RequestPath = $"{context.Request.Method} {context.Request.Path}",
            Headers = context.Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString()),
            Exception = ex.GetType().FullName,
            ex.Message,
            ex.StackTrace,
            InnerException = ex.InnerException?.ToString()
        };

        _logger.LogError(ex, "Unhandled exception: {@ExceptionDump}", dump);
        MetricsExtensions.IncrementExceptions(ErrorCodes.InternalError, ex.GetType().Name);

        return (StatusCodes.Status500InternalServerError,
            ApiResponse.Fail(ErrorCodes.InternalError, "Internal Server Error"));
    }
}
