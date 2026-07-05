namespace Luoli.Common.Models;

/// <summary>
/// 已知业务异常，由全局异常中间件捕获并映射为对应的 errorCode。
/// </summary>
public class BusinessException : Exception
{
    public int ErrorCode { get; }

    public BusinessException(int errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }

    public BusinessException(int errorCode, string message, Exception inner) : base(message, inner)
    {
        ErrorCode = errorCode;
    }
}
