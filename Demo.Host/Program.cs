using Demo.Host;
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

// 注册 Demo 服务
builder.Services.AddSingleton<DemoService>();

var app = builder.Build();

app.UseLuoliCommon();
app.MapControllers();
app.Run();
