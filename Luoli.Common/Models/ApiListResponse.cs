namespace Luoli.Common.Models;

/// <summary>
/// 列表 API 响应模型，额外包含 TotalCount。
/// </summary>
public class ApiListResponse<T>
{
    public List<T> Data { get; set; } = [];
    public int TotalCount { get; set; }
    public bool Ok { get; set; }
    public string Msg { get; set; } = "";
    public int ErrorCode { get; set; }

    public static ApiListResponse<T> Success(List<T> data, int totalCount, string msg = "Success")
        => new() { Data = data, TotalCount = totalCount, Ok = true, Msg = msg, ErrorCode = ErrorCodes.Success };

    public static ApiListResponse<T> Fail(int errorCode, string? msg = null)
        => new() { Ok = false, Msg = msg ?? ErrorCodes.GetMessage(errorCode), ErrorCode = errorCode };
}
