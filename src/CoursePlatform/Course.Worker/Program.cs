using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<CourseWorker>();

using var host = builder.Build();
await host.RunAsync();

/// <summary>课程后台宿主占位服务，等待停机信号，尚未消费媒体任务。</summary>
internal sealed class CourseWorker : BackgroundService
{
    /// <summary>记录后台服务启停事件的日志器。</summary>
    private readonly ILogger<CourseWorker> _logger;

    /// <summary>初始化CourseWorker。</summary>
    /// <param name="logger">记录后台服务启停事件的日志器。</param>
    public CourseWorker(ILogger<CourseWorker> logger)
    {
        _logger = logger;
    }

    /// <summary>记录宿主启动状态并等待停机信号。</summary>
    /// <param name="stoppingToken">宿主请求停机时触发的取消信号。</param>
    /// <returns>随宿主取消而结束的后台任务。</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Course worker started. Media, preview and learning aggregation queues are ready for implementation.");

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Course worker stopping.");
        }
    }
}
