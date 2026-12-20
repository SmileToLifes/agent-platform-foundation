using System.Net.Http.Json;
using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Constants;
using BuildingBlocks.AspNetCore.Diagnostics;
using BuildingBlocks.AspNetCore.Options;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

/// <summary>检查强类型配置、宿主覆盖顺序和启动校验。</summary>
public sealed partial class AgentsTests
{
    /// <summary>缺少显式设置时模型采用标准请求方式。</summary>
    [Fact]
    public void ApiOptionsDefaultToRest()
    {
        var options = new ApiOptions();
        Assert.Equal(HttpMethodModes.Rest, options.HttpMethodMode);
        Assert.True(options.IsValid);
        Assert.False(options.IsGetPostOnly);
    }

    /// <summary>验证宿主配置可覆盖文件，路由与探针使用已绑定的配置。</summary>
    /// <returns>实际 HTTP 请求验证任务。</returns>
    [Fact]
    public async Task HostOverridesReachOptionsAndProbe()
    {
        using var factory = CreateHost(new HostOptions { Connection = "" });
        using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting(ApiOptions.MethodModeKey, "getpostonly");
            builder.UseSetting("Service:Name", "school-test");
        });
        using var client = host.CreateClient();
        Assert.True(host.Services.GetRequiredService<IOptions<ApiOptions>>().Value.IsGetPostOnly);
        var response = await client.GetFromJsonAsync<ApiResponse<HealthStatus>>("/health/live");
        Assert.Equal("school-test", response!.Data!.Service);
    }

    /// <summary>拒绝空白的必填标识和空模式。</summary>
    /// <param name="key">被覆盖的配置项。</param>
    [Theory]
    [InlineData("Service:Name")]
    [InlineData(ApiOptions.MethodModeKey)]
    public void BlankHostSettingPreventsStartup(string key)
    {
        using var factory = CreateHost(new HostOptions { Connection = "" });
        using var host = factory.WithWebHostBuilder(builder => builder.UseSetting(key, " "));
        var error = Assert.Throws<OptionsValidationException>(() => host.CreateClient());
        Assert.Contains(key, error.Message);
    }

    /// <summary>拼错模式键时阻止启动，避免受限部署意外沿用默认方法。</summary>
    [Fact]
    public void MisspelledModeKeyPreventsStartup()
    {
        using var factory = CreateHost(new HostOptions { Connection = "" });
        using var host = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("Api:HttpMethodMod", HttpMethodModes.GetPostOnly));
        var error = Assert.Throws<InvalidOperationException>(() => host.CreateClient());
        Assert.Contains("HttpMethodMod", error.Message);
    }
}
