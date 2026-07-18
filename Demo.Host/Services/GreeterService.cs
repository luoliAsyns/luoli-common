using Demo.Host.Grpc;
using Grpc.Core;
using Luoli.Common.Grpc;
using Luoli.Common.Logging;

namespace Demo.Host.Services;

/// <summary>
/// gRPC Greeter 服务，返回 GrpcResponse 与 HTTP ApiResponse 格式一致。
/// </summary>
public class GreeterService : Greeter.GreeterBase
{
    private readonly ILogger<GreeterService> _logger;

    public GreeterService(ILogger<GreeterService> logger)
    {
        _logger = logger;
    }

    public override Task<GrpcResponse> SayHello(HelloRequest request, ServerCallContext context)
    {
        using var op = _logger.BeginTimed(
            @event: "grpc.say_hello",
            content: "gRPC greet request",
            input: new { request.Name });

        var reply = new HelloReply
        {
            Message = $"Hello, {request.Name ?? "World"}!"
        };

        op.Complete(reply);
        return Task.FromResult(GrpcResponseBuilder.Success(reply));
    }
}
