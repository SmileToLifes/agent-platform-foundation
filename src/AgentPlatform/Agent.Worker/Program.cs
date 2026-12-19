using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<AgentWorker>();

using var host = builder.Build();
await host.RunAsync();

/// <summary>智能体后台宿主占位服务，启动后等待取消，尚未领取业务任务。</summary>
internal sealed class AgentWorker : BackgroundService
{
    /// <summary>记录后台服务启停事件的日志器。</summary>
    private readonly ILogger<AgentWorker> _logger;
    /// <summary>用于在后台服务退出时通知宿主停止的生命周期控制器。</summary>
    private readonly IHostApplicationLifetime _lifetime;

    /// <summary>初始化AgentWorker。</summary>
    /// <param name="logger">记录后台服务启停事件的日志器。</param>
    /// <param name="lifetime">用于在后台服务退出时通知宿主停止的生命周期控制器。</param>
    public AgentWorker(
    ILogger<AgentWorker> logger,
    IHostApplicationLifetime lifetime)
    {
        _logger = logger;
        _lifetime = lifetime;
    }

    /// <summary>记录宿主启动状态并等待停机信号。</summary>
    /// <param name="stoppingToken">宿主请求停机时触发的取消信号。</param>
    /// <returns>随宿主取消而结束的后台任务。</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Agent worker started. Runtime, knowledge and callback queues are ready for implementation.");

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Agent worker stopping.");
        }
        finally
        {
            _lifetime.StopApplication();
        }
    }
}
