using Identity.Domain.IRepositories;
using Identity.EntityFrameworkCore.Repositories;
using Database.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.EntityFrameworkCore;

/// <summary>按身份模块独立配置注册存储。</summary>
public static class DependencyInjection
{
    /// <summary>注册身份上下文和仓储。</summary>
    /// <param name="services">宿主服务注册集合。</param>
    /// <param name="registration">模块配置与数据库适配器。</param>
    /// <returns>完成注册后的服务集合。</returns>
    public static IServiceCollection AddIdentityPersistence(this IServiceCollection services,
        DatabaseRegistration<IdentityDbContext> registration)
    {
        services.AddPlatformDbContext(registration with { Module = "Identity" });
        return services.AddScoped<IIdentityRepository, IdentityRepository>();
    }
}

