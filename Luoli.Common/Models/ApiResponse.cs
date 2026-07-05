namespace Luoli.Common.Models;

/// <summary>
/// 标准 API 响应模型。
/// </summary>
public class ApiResponse<T>
{
    public T? Data { get; set; }
    public bool Ok { get; set; }
    public string Msg { get; set; } = "";
    public int ErrorCode { get; set; }

    public static ApiResponse<T> Success(T data, string msg = "Success")
        => new() { Data = data, Ok = true, Msg = msg, ErrorCode = ErrorCodes.Success };

    public static ApiResponse<T> Fail(int errorCode, string? msg = null)
        => new() { Ok = false, Msg = msg ?? ErrorCodes.GetMessage(errorCode), ErrorCode = errorCode };
}

/// <summary>
/// 非泛型 ApiResponse，用于无返回数据的场景。
/// </summary>
public class ApiResponse : ApiResponse<object?>
{
    public static new ApiResponse Success(string msg = "Success")
        => new() { Ok = true, Msg = msg, ErrorCode = ErrorCodes.Success };

    public static new ApiResponse Fail(int errorCode, string? msg = null)
        => new() { Ok = false, Msg = msg ?? ErrorCodes.GetMessage(errorCode), ErrorCode = errorCode };
}
