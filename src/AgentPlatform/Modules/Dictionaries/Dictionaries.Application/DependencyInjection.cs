using Dictionaries.Application.Contracts.IServices;
using Dictionaries.Application.Services;
using Dictionaries.Domain.IServices;
using Dictionaries.Domain.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Dictionaries.Application;

/// <summary>字典模块的业务服务注册入口。</summary>
public static class DependencyInjection
{
    /// <summary>按作用域注册字典领域规则与应用服务。</summary>
    /// <param name="services">宿主服务集合。</param>
    /// <returns>已注册字典业务服务的集合。</returns>
    public static IServiceCollection AddDictionariesApplication(this IServiceCollection services) =>
        services.AddScoped<IDictionaryDomainService, DictionaryDomainService>()
            .AddScoped<IDictionaryAppService, DictionaryAppService>();
}
