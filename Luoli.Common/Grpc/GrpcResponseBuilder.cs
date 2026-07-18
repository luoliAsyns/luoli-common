using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;

namespace Luoli.Common.Grpc;

/// <summary>
/// GrpcResponse 工厂方法。
/// </summary>
public static class GrpcResponseBuilder
{
    /// <summary>
    /// 成功响应，自动将 data 打包为 Any。
    /// </summary>
    public static GrpcResponse Success(IMessage data, string msg = "Success")
    {
        return new GrpcResponse
        {
            Data = Any.Pack(data),
            Ok = true,
            Msg = msg
        };
    }

    /// <summary>
    /// 失败响应（无 data）。
    /// </summary>
    public static GrpcResponse Fail(int code, string msg)
    {
        return new GrpcResponse
        {
            Ok = false,
            Msg = msg,
            Code = code
        };
    }
}
