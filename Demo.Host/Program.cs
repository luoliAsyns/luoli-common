using Demo.Host;
using Demo.Host.Services;
using FastEndpoints;
using Luoli.Common.Logging;
using Luoli.Common.Middleware;
using Luoli.Common.Models;

var builder = WebApplication.CreateBuilder(args);

builder.AddLuoliCommon(options =>
{
    options.AppName = "Demo.Host";
    options.Logging = new LoggingOptions
    {
        LogFolder = Path.Combine(AppContext.BaseDirectory, "logs"),
        RetentionDays = 7
    };
});

// FastEndpoints
builder.Services.AddFastEndpoints();

// gRPC
builder.Services.AddGrpc();

// 注册 Demo 服务
builder.Services.AddSingleton<DemoService>();

var app = builder.Build();

app.UseLuoliCommon();
app.UseLuoliFastEndpoints();

// gRPC 端点
app.MapGrpcService<GreeterService>();

app.Run();
