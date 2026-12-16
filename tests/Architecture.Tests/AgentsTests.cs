using System.Net;
using System.Net.Http.Json;
using System.Xml.Linq;
using BuildingBlocks.AspNetCore.Api;
using Agents.Application.Contracts;
using Agents.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>验证五层项目引用、访问范围以及真实数据库中的列表查询。</summary>
public sealed class AgentsTests
{
    /// <summary>由测试输出目录定位的源码根目录，供项目引用及宿主测试使用。</summary>
    private static readonly string Source = Path.GetFullPath("../../../../../src", AppContext.BaseDirectory);

    /// <summary>检查五层项目引用，并限制领域和应用契约项目引入外部依赖。</summary>
    [Fact]
    public void ProjectReferencesFollowLayerBoundaries()
    {
        var expected = new Dictionary<string, string[]>
        {
            ["Agents.Domain"] = [],
            ["Agents.Application.Contracts"] = [],
            ["Agents.Application"] = ["Agents.Application.Contracts", "Agents.Domain"],
            ["Agents.EntityFrameworkCore"] = ["Agents.Domain", "Database.EntityFrameworkCore"],
            ["Agents.HttpApi"] = ["Agents.Application.Contracts", "BuildingBlocks.AspNetCore"]
        };
        foreach (var (project, references) in expected)
        {
            var xml = XDocument.Load(Path.Combine(Source, "AgentPlatform", "Modules", "Agents", project, project + ".csproj"));
            var actual = xml.Descendants("ProjectReference")
                .Select(x => Path.GetFileNameWithoutExtension(x.Attribute("Include")!.Value.Replace('\\', '/')));
            Assert.Equal(references, actual.Order(StringComparer.Ordinal).ToArray());
            if (project is "Agents.Domain" or "Agents.Application.Contracts")
            {
                Assert.Empty(xml.Descendants("PackageReference"));
                Assert.Empty(xml.Descendants("FrameworkReference"));
            }
        }
    }

    /// <summary>创建使用独立数据库配置的测试宿主，可按用例注入读取范围。</summary>
    /// <param name="connection">仅供本次测试使用的数据库连接串。</param>
    /// <param name="access">可选的测试读取范围，省略时使用宿主身份校验。</param>
    /// <returns>由调用方负责释放的测试宿主工厂。</returns>
    private static WebApplicationFactory<Program> CreateHost(string connection, AgentReadScope? access = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseContentRoot(Path.Combine(Source, "AgentPlatform", "Agent.Api"));
            builder.UseSetting("Database:Modules:Agents:ConnectionStringName", "AgentsTest");
            builder.UseSetting("ConnectionStrings:AgentsTest", connection);
            if (access != null)
                builder.ConfigureServices(s => s.AddSingleton<IAgentReadAccess>(new TestAccess(access)));
        });

    /// <summary>为集成测试注入固定读取范围，避免依赖外部登录服务。</summary>
    /// <param name="Current">测试指定的工作空间和所有者。</param>
    private sealed record TestAccess(AgentReadScope Current) : IAgentReadAccess;

    /// <summary>验证匿名请求不能通过请求头选择工作空间，且数据库缺失时仅就绪检查失败。</summary>
    /// <returns>覆盖列表与健康端点的测试任务。</returns>
    [Fact]
    public async Task AnonymousRequestsCannotSupplyTheirOwnScope()
    {
        await using var host = CreateHost("");
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Add("X-Request-Id", "test-request");
        client.DefaultRequestHeaders.Add("X-Workspace-Id", Guid.NewGuid().ToString());
        var response = await client.GetFromJsonAsync<ApiResponse<AgentDto[]>>("/api/v1/agents");
        Assert.Equal("test-request", response!.RequestId);
        Assert.Empty(response.Data!);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready")).StatusCode);
    }

    /// <summary>验证重复迁移、有效编码唯一性、跨空间及跨用户隔离和软删除过滤。</summary>
    /// <returns>包含临时数据写入、HTTP 查询与清理的测试任务。</returns>
    [PostgresFact]
    public async Task MigratedDatabaseFiltersWorkspaceOwnerAndDeletedRows()
    {
        var connection = Environment.GetEnvironmentVariable("AGENTS_TEST_DATABASE")!;
        var workspace = Guid.CreateVersion7();
        var owner = Guid.CreateVersion7();
        await using var host = CreateHost(connection, new AgentReadScope(workspace, owner));
        using var client = host.CreateClient();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        Assert.True(connection == db.Database.GetConnectionString());
        if (!await db.Database.CanConnectAsync())
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready")).StatusCode);
        await db.Database.MigrateAsync();
        await db.Database.MigrateAsync();
        Assert.Contains("20261216142245_InitialAgents", await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.False(db.Database.HasPendingModelChanges());
        var otherWorkspace = Guid.CreateVersion7();
        var id = Guid.CreateVersion7();
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO agent.agent_info (id, workspace_id, owner_id, code, name, status, deleted_at)
                VALUES ({id}, {workspace}, {owner}, 'a', '智能体', 'active', NULL),
                       ({Guid.CreateVersion7()}, {workspace}, {owner}, 'a', 'deleted', 'active', now()),
                       ({Guid.CreateVersion7()}, {workspace}, {Guid.CreateVersion7()}, 'b', 'other', 'active', NULL),
                       ({Guid.CreateVersion7()}, {otherWorkspace}, {owner}, 'a', 'other', 'active', NULL)
                """);
            var error = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
                db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO agent.agent_info (id, workspace_id, owner_id, code, name, status)
                    VALUES ({Guid.CreateVersion7()}, {workspace}, {owner}, 'a', 'duplicate', 'active')
                    """));
            Assert.Equal(Npgsql.PostgresErrorCodes.UniqueViolation, error.SqlState);
            var result = await client.GetFromJsonAsync<ApiResponse<AgentDto[]>>("/api/v1/agents");
            Assert.Equal(id, Assert.Single(result!.Data!).Id);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
        }
        finally
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM agent.agent_info WHERE workspace_id IN ({workspace}, {otherWorkspace})");
        }
    }

    /// <summary>仅在指定独立 PostgreSQL 测试库时运行会写入数据库的测试。</summary>
    private sealed class PostgresFactAttribute : FactAttribute
    {
        /// <summary>未配置独立测试库时跳过该用例，避免误写默认连接。</summary>
        public PostgresFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AGENTS_TEST_DATABASE")))
                Skip = "Set AGENTS_TEST_DATABASE to an isolated PostgreSQL test database.";
        }
    }
}
