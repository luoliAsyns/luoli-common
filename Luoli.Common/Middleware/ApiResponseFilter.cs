using Luoli.Common.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Luoli.Common.Middleware;

/// <summary>
/// 自动将 Controller 返回值包装为 ApiResponse 的 Action Filter。
/// 已包装为 ApiResponse / ApiListResponse 的返回值不重复包装。
/// </summary>
public class ApiResponseFilter : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ObjectResult objectResult)
        {
            var value = objectResult.Value;

            // 已经是 ApiResponse 则不重复包装
            if (value is ApiResponse)
            {
                await next();
                return;
            }

            // 已经是 ApiListResponse 则不重复包装
            if (IsApiListResponse(value))
            {
                await next();
                return;
            }

            // 自动包装
            var wrapped = WrapSuccess(value);
            objectResult.Value = wrapped;
            objectResult.StatusCode ??= 200;
        }
        else if (context.Result is EmptyResult or StatusCodeResult or NoContentResult)
        {
            var statusCode = context.Result is StatusCodeResult scr ? scr.StatusCode : 200;
            var objectResult2 = new ObjectResult(ApiResponse.Success())
            {
                StatusCode = statusCode
            };
            context.Result = objectResult2;
        }

        await next();
    }

    private static ApiResponse WrapSuccess(object? value)
    {
        if (value == null)
        {
            return ApiResponse.Success();
        }

        var type = value.GetType();
        if (type.IsGenericType)
        {
            var genericDef = type.GetGenericTypeDefinition();
            if (genericDef == typeof(List<>) || genericDef == typeof(IList<>) || genericDef == typeof(IEnumerable<>))
            {
                return WrapListResponse(type, value);
            }
        }

        // 普通对象：用反射构造 ApiResponse<T>
        var responseType = typeof(ApiResponse<>).MakeGenericType(type);
        var method = responseType.GetMethod("Success", [type, typeof(string)])!;
        return (ApiResponse)method.Invoke(null, [value, "Success"])!;
    }

    private static ApiResponse WrapListResponse(Type type, object value)
    {
        var itemType = type.GetGenericArguments()[0];
        var responseType = typeof(ApiListResponse<>).MakeGenericType(itemType);

        // 获取 Count
        var count = 0;
        var countProp = type.GetProperty("Count");
        if (countProp != null)
        {
            count = (int)countProp.GetValue(value)!;
        }

        var listValue = value;
        // 如果是 IEnumerable<T> 但不是 List<T>，转为 List<T>
        var listType = typeof(List<>).MakeGenericType(itemType);
        if (!listType.IsAssignableFrom(type))
        {
            var toListMethod = typeof(Enumerable).GetMethod("ToList")!.MakeGenericMethod(itemType);
            listValue = toListMethod.Invoke(null, [value]);
        }

        var method = responseType.GetMethod("Success", [listType, typeof(int), typeof(string)])!;
        return (ApiResponse)method.Invoke(null, [listValue, count, "Success"])!;
    }

    private static bool IsApiListResponse(object? value)
    {
        if (value == null) return false;
        var type = value.GetType();
        while (type != null)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ApiListResponse<>))
                return true;
            type = type.BaseType;
        }
        return false;
    }
}
