using ModelGateway.Domain.Entities;
using Database.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ModelGateway.EntityFrameworkCore;

/// <summary>模型网关独立上下文，调用事实按工作空间与调用 ID 去重。</summary>
public sealed class ModelGatewayDbContext : DbContext
{
    /// <summary>当前部署选择的数据库适配器。</summary>
    private readonly IDatabaseProvider<ModelGatewayDbContext> _provider;

    /// <summary>初始化ModelGatewayDbContext。</summary>
    /// <param name="options">模块数据库配置。</param>
    /// <param name="provider">当前部署选择的数据库适配器。</param>
    public ModelGatewayDbContext(DbContextOptions<ModelGatewayDbContext> options,
    IDatabaseProvider<ModelGatewayDbContext> provider) : base(options)
    {
        _provider = provider;
    }

    /// <summary>映射模型调用记录及工作空间、模型和智能体的时间索引。</summary>
    /// <param name="modelBuilder">模型网关模型构建器。</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var b = modelBuilder.Entity<ModelCall>();
        b.ToTable("model_call");
        b.HasKey(x => new { x.WorkspaceId, x.CallId });
        b.Property(x => x.WorkspaceId).HasColumnName("workspace_id");
        b.Property(x => x.CallId).HasColumnName("call_id");
        b.Property(x => x.ExecutionId).HasColumnName("execution_id");
        b.Property(x => x.AgentId).HasColumnName("agent_id");
        b.Property(x => x.AgentName).HasColumnName("agent_name").HasMaxLength(256);
        b.Property(x => x.VersionId).HasColumnName("agent_version_id");
        b.Property(x => x.NodeId).HasColumnName("node_id").HasMaxLength(256);
        b.Property(x => x.NodeName).HasColumnName("node_name").HasMaxLength(256);
        b.Property(x => x.ModelId).HasColumnName("model_id");
        b.Property(x => x.ModelName).HasColumnName("model_name").HasMaxLength(256);
        b.Property(x => x.ModelRevisionId).HasColumnName("model_revision_id");
        b.Property(x => x.StartedAt).HasColumnName("started_at");
        b.Property(x => x.Success).HasColumnName("success");
        b.Property(x => x.InputTokens).HasColumnName("input_tokens");
        b.Property(x => x.OutputTokens).HasColumnName("output_tokens");
        b.Property(x => x.TotalTokens).HasColumnName("total_tokens");
        b.HasIndex(x => new { x.WorkspaceId, x.StartedAt });
        b.HasIndex(x => new { x.WorkspaceId, x.ModelId, x.StartedAt });
        b.HasIndex(x => new { x.WorkspaceId, x.AgentId, x.StartedAt });
        _provider.ConfigureModel(modelBuilder);
    }
}
