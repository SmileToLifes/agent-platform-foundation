using ModelGateway.Application.Contracts.Access;
using ModelGateway.Application.Contracts.Contexts;
using ModelGateway.Application.Contracts.Dtos;
using ModelGateway.Application.Contracts.IServices;
using ModelGateway.Application.Contracts.Requests;
using ModelGateway.Application.Contracts.Results;
using ModelGateway.Application.Contracts.Summaries;
using ModelGateway.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using BuildingBlocks.AspNetCore.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

/// <summary>用实际 HTTP 管道核对模型、智能体和节点的消耗统计。</summary>
public sealed partial class AgentsTests
{
    /// <summary>仅用于测试的工作空间用量管理员。</summary>
    private sealed class UsageAdmin : IUsageAccess
    {
        /// <summary>允许查看的工作空间。</summary>
        public Guid? WorkspaceId { get; init; }
    }

    /// <summary>验证匿名主体不能指定工作空间读取统计。</summary>
    /// <returns>页面与接口的拒绝测试。</returns>
    [Xunit.Fact]
    public async Task UsageRequiresWorkspacePermission()
    {
        await using var host = CreateHost(new HostOptions { Connection = "" });
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Add("X-Workspace-Id", Guid.NewGuid().ToString());
        foreach (var url in new[] { "/admin/models/usage", "/api/v1/models/usage" })
            Xunit.Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(url)).StatusCode);
    }

    /// <summary>将两名智能体和多次节点调用写入独立库，验证日期、授权、幂等和模型筛选。</summary>
    /// <returns>用量页面及接口集成测试。</returns>
    [PostgresFact]
    public async Task ModelUsageRollsUpWithoutDoubleCounting()
    {
        var connection = Environment.GetEnvironmentVariable("AGENTS_TEST_DATABASE")!;
        var ws = Guid.NewGuid();
        var other = Guid.NewGuid();
        await using var factory = CreateHost(new HostOptions { Connection = connection });
        await using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Database:Modules:ModelGateway:ConnectionStringName", "AgentsTest");
            builder.ConfigureServices(s => s.AddSingleton<IUsageAccess>(new UsageAdmin { WorkspaceId = ws }));
        });
        using var client = host.CreateClient();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ModelGatewayDbContext>();
        Xunit.Assert.True(connection == db.Database.GetConnectionString());
        await db.Database.MigrateAsync();
        Xunit.Assert.False(db.Database.HasPendingModelChanges());
        var meter = scope.ServiceProvider.GetRequiredService<IUsageRecordingAppService>();
        var node = new ModelNodeDto
        {
            AgentId = Guid.NewGuid(),
            AgentName = "教务助手",
            NodeId = "answer",
            NodeName = "回答",
            ModelId = Guid.NewGuid(),
            ModelName = "模型甲",
            ModelRevisionId = Guid.NewGuid()
        };
        var call = new ModelInvocationContext
        {
            WorkspaceId = ws,
            ExecutionId = Guid.NewGuid(),
            VersionId = Guid.NewGuid(),
            CallId = Guid.NewGuid(),
            Node = node
        };
        var time = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        const string dates = "?from=2026-01-01&through=2026-01-01";
        const string url = "/api/v1/models/usage" + dates;
        try
        {
            await meter.RecordAsync(new RecordUsageRequest { Call = call, Started = time, Success = true, Input = 10, Output = 5, Total = null }, default);
            await meter.RecordAsync(new RecordUsageRequest { Call = call, Started = time, Success = true, Input = 10, Output = 5, Total = null }, default);
            await meter.RecordAsync(new RecordUsageRequest
            {
                Call = call with { CallId = Guid.NewGuid() },
                Started = time,
                Success = true,
                Input = 3,
                Output = 2,
                Total = 6
            }, default);
            await meter.RecordAsync(new RecordUsageRequest
            {
                Call = call with { CallId = Guid.NewGuid(), Node = node with { NodeId = "review" } },
                Started = time,
                Success = false,
                Input = null,
                Output = null,
                Total = null
            }, default);
            await meter.RecordAsync(new RecordUsageRequest
            {
                Call = call with { CallId = Guid.NewGuid(), VersionId = Guid.NewGuid() },
                Started = time,
                Success = true,
                Input = 0,
                Output = 0,
                Total = 0
            }, default);
            var second = node with { AgentId = Guid.NewGuid(), ModelId = Guid.NewGuid(), ModelName = "模型乙" };
            await meter.RecordAsync(new RecordUsageRequest
            {
                Call = call with { CallId = Guid.NewGuid(), Node = second },
                Started = time,
                Success = true,
                Input = null,
                Output = null,
                Total = 9
            }, default);
            await meter.RecordAsync(new RecordUsageRequest
            {
                Call = call with { WorkspaceId = other },
                Started = time,
                Success = true,
                Input = 800,
                Output = 200,
                Total = null
            }, default);
            await meter.RecordAsync(new RecordUsageRequest
            {
                Call = call with { CallId = Guid.NewGuid() },
                Started = time.AddDays(1),
                Success = true,
                Input = 300,
                Output = 10,
                Total = null
            }, default);

            var all = (await client.GetFromJsonAsync<ApiResponse<UsageReportResult>>(url))!.Data!;
            Xunit.Assert.Equal(new TokenUsageSummary { Calls = 5, Failures = 1, Input = 13, Output = 7, Total = 30, Missing = 1 }, all.Summary);
            Xunit.Assert.Equal(2, all.Models.Length);
            Xunit.Assert.Equal(2, all.Agents.Length);
            Xunit.Assert.Equal(4, all.Nodes.Length);
            Xunit.Assert.Equal(21, all.Nodes[0].Usage.Total);
            Xunit.Assert.Null(all.Nodes.Single(x => x.Id == "review").Usage.Total);
            var filtered = (await client.GetFromJsonAsync<ApiResponse<UsageReportResult>>(
                url + $"&modelId={second.ModelId}&agentId={second.AgentId}"))!.Data!;
            Xunit.Assert.Equal(9, Xunit.Assert.Single(filtered.Nodes).Usage.Total);
            Xunit.Assert.Null(filtered.Summary.Input);
            Xunit.Assert.Equal(HttpStatusCode.BadRequest,
                (await client.GetAsync("/api/v1/models/usage?from=2026-02-01&through=2026-01-01")).StatusCode);
            var page = await client.GetStringAsync("/admin/models/usage" + dates);
            Xunit.Assert.Contains("review", page);
            Xunit.Assert.Contains($"modelId={node.ModelId}", page);
            Xunit.Assert.Contains($"agentId={node.AgentId}", page);
        }
        finally
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM model_gateway.model_call WHERE workspace_id IN ({ws}, {other})");
        }
    }
}
