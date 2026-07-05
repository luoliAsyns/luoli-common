namespace Luoli.Common.Models;

/// <summary>
/// 通用错误码定义。业务项目应在 4000-8999 范围内自行扩展。
/// </summary>
public static class ErrorCodes
{
    // -- 成功 --
    public const int Success = 0;

    // -- 客户端错误 (1000-1999) --
    public const int ValidationError = 1000;
    public const int BadRequest = 1001;
    public const int NotFound = 1002;

    // -- 服务端错误 (2000-2999) --
    public const int InternalError = 2000;
    public const int ServiceUnavailable = 2001;

    // -- 未分类 --
    public const int Unknown = 9999;

    public static string GetMessage(int errorCode) => errorCode switch
    {
        Success => "Success",
        ValidationError => "Validation Error",
        BadRequest => "Bad Request",
        NotFound => "Not Found",
        InternalError => "Internal Server Error",
        ServiceUnavailable => "Service Unavailable",
        Unknown => "Unknown Error",
        _ => errorCode is >= 4000 and <= 8999
            ? "Business Error"
            : "Unknown Error"
    };
}
