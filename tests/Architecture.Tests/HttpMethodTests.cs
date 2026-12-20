using BuildingBlocks.AspNetCore.Options;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using Architecture.Tests.Controllers;
using Dictionaries.Application.Contracts.Access;
using Dictionaries.Application.Contracts.Results;
using Dictionaries.Application.Contracts.Scopes;
using Dictionaries.Domain.Entities;
using Dictionaries.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>校验不同学校部署模式下路由、权限与业务协议的一致性。</summary>
public sealed partial class AgentsTests
{
    /// <summary>共享写入路径时指定原操作的请求头。</summary>
    private const string MethodHeader = "X-HTTP-Method-Override";

    /// <summary>受限模式只接受 POST 并要求明确选择操作，标准模式保留原方法。</summary>
    /// <param name="mode">部署配置。</param>
    /// <returns>独立测试宿主中的路由匹配检查。</returns>
    [Theory]
    [InlineData("Rest")]
    [InlineData("GetPostOnly")]
    public async Task MethodModeSelectsOnlyDeclaredOperations(string mode)
    {
        await using var factory = CreateHost(new HostOptions { Connection = "" });
        await using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting(ApiOptions.MethodModeKey, mode);
            builder.ConfigureServices(services =>
                services.AddControllers().AddApplicationPart(typeof(MethodProbeController).Assembly));
        });
        using var client = host.CreateClient();
        var restricted = mode == "GetPostOnly";
        const string path = "/method-probe";
        foreach (var verb in new[] { HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete })
        {
            using var original = new HttpRequestMessage(verb, path);
            using var response = await client.SendAsync(original);
            Assert.Equal(restricted ? HttpStatusCode.MethodNotAllowed : HttpStatusCode.OK, response.StatusCode);
            using var converted = new HttpRequestMessage(HttpMethod.Post, path);
            converted.Headers.Add(MethodHeader, verb.Method);
            using var post = await client.SendAsync(converted);
            Assert.Equal(restricted ? HttpStatusCode.OK : HttpStatusCode.MethodNotAllowed, post.StatusCode);
            if (restricted) Assert.Equal(verb.Method, await post.Content.ReadAsStringAsync());
        }
        if (!restricted) return;
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(path, null)).StatusCode);
        foreach (var invalid in new[] { "GET", "TRACE", "POST", "DELETE,PUT" })
        {
            using var bad = new HttpRequestMessage(HttpMethod.Post, path);
            bad.Headers.Add(MethodHeader, invalid);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.SendAsync(bad)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/dictionaries/test",
            new { name = "测试", rowVersion = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
    }

    /// <summary>拼错模式必须阻止启动，避免意外开放原请求方式。</summary>
    [Fact]
    public void InvalidHttpMethodModeStopsStartup()
    {
        using var factory = CreateHost(new HostOptions { Connection = "" });
        using var host = factory.WithWebHostBuilder(b => b.UseSetting(ApiOptions.MethodModeKey, "invalid"));
        var error = Assert.Throws<OptionsValidationException>(() => host.CreateClient());
        Assert.Contains(ApiOptions.MethodModeKey, error.Message);
    }

    /// <summary>受限模式使用原路径和原请求体写入，校验固定路径与编码重名时的行为。</summary>
    /// <returns>在独立工作空间执行的数据库测试。</returns>
    [PostgresFact]
    public async Task RestrictedDictionaryPreservesRoutesAndBody()
    {
        var connection = Environment.GetEnvironmentVariable("AGENTS_TEST_DATABASE")!;
        var workspace = Guid.NewGuid();
        var identity = new DictionaryIdentity
        {
            Current = new DictionaryScope { WorkspaceId = workspace, ActorId = Guid.NewGuid(), CanManage = true }
        };
        await using var factory = CreateHost(new HostOptions { Connection = connection });
        await using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting(ApiOptions.MethodModeKey, "GetPostOnly");
            builder.UseSetting("Database:Modules:Dictionaries:ConnectionStringName", "AgentsTest");
            builder.ConfigureServices(s => s.AddSingleton<IDictionaryAccess>(identity));
        });
        using var client = host.CreateClient();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DictionariesDbContext>();
        Assert.True(db.Database.GetConnectionString() == connection);
        await db.Database.MigrateAsync();
        const string root = "/api/v1/dictionaries";
        const string path = root + "/tool_category";
        var body = new { name = "教学", rowVersion = 0 };
        try
        {
            Assert.Equal(HttpStatusCode.MethodNotAllowed, (await client.PutAsJsonAsync(path, body)).StatusCode);
            (await client.PostAsJsonAsync(path, body)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(path, body)).StatusCode);
            (await client.PostAsJsonAsync(path + "/items/teaching", body)).EnsureSuccessStatusCode();
            var list = await client.GetFromJsonAsync<DictionaryResult>(path + "/items?includeDisabled=true");
            Assert.Equal("teaching", Assert.Single(list!.Items).Code);
            foreach (var operation in new[] { "validate", "resolve" })
            {
                var route = root + "/" + operation;
                (await client.PostAsJsonAsync(route, new { dictionaryCode = "tool_category", codes = new[] { "teaching" } }))
                    .EnsureSuccessStatusCode();
                using var explicitPut = new HttpRequestMessage(HttpMethod.Post, route) { Content = JsonContent.Create(body) };
                explicitPut.Headers.Add(MethodHeader, "PUT");
                (await client.SendAsync(explicitPut)).EnsureSuccessStatusCode();
            }
            Assert.Equal(3, await db.Set<DictionaryDefinition>().CountAsync(x => x.WorkspaceId == workspace));
        }
        finally
        {
            await db.Set<DictionaryOutbox>().Where(x => x.WorkspaceId == workspace).ExecuteDeleteAsync();
            await db.Set<DictionaryItem>().Where(x => x.WorkspaceId == workspace).ExecuteDeleteAsync();
            await db.Set<DictionaryDefinition>().Where(x => x.WorkspaceId == workspace).ExecuteDeleteAsync();
        }
    }
}
