using Database.EntityFrameworkCore.Options;
using Database.Abstractions.Options;
using Database.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Database.EntityFrameworkCore;

/// <summary>为各业务模块统一选择和注册数据库上下文。</summary>
public static class DependencyInjection
{
    /// <summary>按模块配置选定唯一的数据库提供程序，并固定本次启动使用的连接。</summary>
    /// <typeparam name="TContext">独占本模块数据模型和迁移历史的上下文类型。</typeparam>
    /// <param name="services">宿主的服务注册集合。</param>
    /// <param name="registration">模块配置与数据库适配器。</param>
    /// <returns>已注册提供程序及上下文的服务集合。</returns>
    /// <exception cref="InvalidOperationException">配置无效或无法唯一选定提供程序。</exception>
    public static IServiceCollection AddPlatformDbContext<TContext>(
        this IServiceCollection services, DatabaseRegistration<TContext> registration) where TContext : DbContext
    {
        var module = registration.Module ?? throw new InvalidOperationException("未指定数据库模块名。");
        var providers = registration.Providers;
        var configuration = registration.Configuration;
        var settings = DatabaseOptions.Resolve(new DatabaseSettingsRequest { Configuration = configuration, Module = module });
        var provider = providers.SingleOrDefault(p =>
            string.Equals(p.Name, settings.Provider, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                $"No database provider registered for {module}. Available: {string.Join(", ", providers.Select(p => p.Name))}.");
        provider.Validate(settings);

        // 每个上下文在启动时固定配置，避免运行中连接与已缓存模型错配。
        var connection = configuration.GetConnectionString(settings.ConnectionStringName);
        services.AddSingleton(provider);
        return services.AddDbContext<TContext>(options =>
            provider.Configure(new DatabaseConnectionOptions
            {
                Builder = options,
                ConnectionString = connection,
                CommandTimeout = settings.CommandTimeout
            }));
    }
}
