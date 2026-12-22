using Dictionaries.Application.Contracts.Access;
using Dictionaries.Application.Contracts.Results;
using Dictionaries.Application.Contracts.Scopes;
using Dictionaries.Domain.Entities;
using Dictionaries.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>通过真实 HTTP 和 PostgreSQL 验证字典权限、约束和变更事件。</summary>
public sealed partial class AgentsTests
{
    /// <summary>仅供集成测试替换宿主权限来源。</summary>
    private sealed class DictionaryIdentity : IDictionaryAccess
    {
        /// <summary>当前测试模拟的字典访问范围。</summary>
        public DictionaryScope? Current { get; set; }
    }

    /// <summary>匿名请求即使附加工作空间头也不能获取字典。</summary>
    /// <returns>授权检查任务。</returns>
    [Fact]
    public async Task DictionaryRequiresIdentity()
    {
        await using var host = CreateHost(new HostOptions { Connection = "" });
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Add("X-Workspace-Id", Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/dictionaries")).StatusCode);
    }

    /// <summary>验证迁移、隔离、版本控制、排序、停用和历史解析。</summary>
    /// <returns>真实数据库集成测试任务。</returns>
    [PostgresFact]
    public async Task DictionaryLifecycle()
    {
        var connection = Environment.GetEnvironmentVariable("AGENTS_TEST_DATABASE")!;
        var workspace = Guid.NewGuid();
        var other = Guid.NewGuid();
        var actor = Guid.NewGuid();
        var identity = new DictionaryIdentity();
        await using var factory = CreateHost(new HostOptions { Connection = connection });
        await using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:Modules:Dictionaries:ConnectionStringName", "AgentsTest");
            builder.ConfigureServices(s => s.AddSingleton<IDictionaryAccess>(identity));
        });
        using var client = host.CreateClient();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DictionariesDbContext>();
        Assert.True(db.Database.GetConnectionString() == connection);
        await db.Database.MigrateAsync();
        Assert.False(db.Database.HasPendingModelChanges());
        const string root = "/api/v1/dictionaries";
        const string definition = root + "/tool_category";
        const string items = definition + "/items";
        var body = new { name = "分类", sortOrder = 0, rowVersion = 0, isEnabled = true };
        var codes = new { dictionaryCode = "tool_category", codes = new[] { "teaching" } };
        var admin = new DictionaryScope { WorkspaceId = workspace, ActorId = actor, CanManage = true };
        try
        {
            identity.Current = new DictionaryScope { WorkspaceId = workspace, ActorId = actor, CanManage = false };
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync(definition, body)).StatusCode);
            identity.Current = admin;
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(root + "/Bad", body)).StatusCode);
            (await client.PutAsJsonAsync(definition, body)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync(definition, body)).StatusCode);
            (await client.PutAsJsonAsync(items + "/teaching", body with { name = "教学" })).EnsureSuccessStatusCode();
            (await client.PutAsJsonAsync(items + "/admin", body with { name = "管理" })).EnsureSuccessStatusCode();
            var list = await client.GetFromJsonAsync<DictionaryResult>(items);
            Assert.Equal(["admin", "teaching"], list!.Items.Select(x => x.Code));
            (await client.PostAsJsonAsync(root + "/validate", codes)).EnsureSuccessStatusCode();
            var disabled = body with { isEnabled = false, rowVersion = 1 };
            (await client.PutAsJsonAsync(definition, disabled)).EnsureSuccessStatusCode();
            Assert.Empty((await client.GetFromJsonAsync<DictionaryResult>(items))!.Items);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(root + "/validate", codes)).StatusCode);
            var history = await (await client.PostAsJsonAsync(root + "/resolve", codes))
                .Content.ReadFromJsonAsync<DictionaryResult>();
            Assert.False(Assert.Single(history!.Items).IsAvailable);
            Assert.Equal("教学", history.Items[0].Entry.Name);
            (await client.PutAsJsonAsync(items + "/admin", disabled)).EnsureSuccessStatusCode();
            (await client.PutAsJsonAsync(definition, body with { rowVersion = 2 })).EnsureSuccessStatusCode();
            Assert.Equal("teaching", Assert.Single((await client.GetFromJsonAsync<DictionaryResult>(items))!.Items).Code);
            var edits = await Task.WhenAll(client.PutAsJsonAsync(items + "/teaching", body with { rowVersion = 1, name = "甲" }),
                client.PutAsJsonAsync(items + "/teaching", body with { rowVersion = 1, name = "乙" }));
            Assert.Single(edits, x => x.StatusCode == HttpStatusCode.Conflict);
            Assert.Single(edits, x => x.StatusCode == HttpStatusCode.OK);
            Assert.Equal(7, await db.Set<DictionaryOutbox>().CountAsync(x => x.WorkspaceId == workspace));
            identity.Current = new DictionaryScope { WorkspaceId = other, ActorId = actor, CanManage = true };
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(items)).StatusCode);
            (await client.PutAsJsonAsync(definition, body)).EnsureSuccessStatusCode();
            Assert.Empty((await client.GetFromJsonAsync<DictionaryResult>(items))!.Items);
            var original = await db.Set<DictionaryItem>().AsNoTracking().FirstAsync(x => x.WorkspaceId == workspace);
            db.Add(original with { Id = Guid.CreateVersion7(), WorkspaceId = other });
            var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal("23503", Assert.IsType<Npgsql.PostgresException>(error.InnerException).SqlState);
        }
        finally
        {
            await db.Set<DictionaryOutbox>().Where(x => x.WorkspaceId == workspace || x.WorkspaceId == other).ExecuteDeleteAsync();
            await db.Set<DictionaryItem>().Where(x => x.WorkspaceId == workspace || x.WorkspaceId == other).ExecuteDeleteAsync();
            await db.Set<DictionaryDefinition>().Where(x => x.WorkspaceId == workspace || x.WorkspaceId == other).ExecuteDeleteAsync();
        }
    }
}
