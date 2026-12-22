using Agents.Domain.Entities;
using Agents.EntityFrameworkCore;
using Database.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace Agents.Migrations.PostgreSql;

/// <summary>为智能体迁移包配置 PostgreSQL 时间默认值和仅覆盖未删除行的索引。</summary>
public sealed class AgentsPostgreSqlProvider : PostgreSqlProvider<AgentsDbContext>
{
    /// <summary>智能体模块业务表与迁移历史表所属的数据库模式。</summary>
    protected override string Schema => "agent";

    /// <summary>使用数据库时钟填充初始时间，并为未删除行建立唯一和查询索引。</summary>
    /// <param name="model">待追加专有映射的模型构建器。</param>
    protected override void ConfigureModule(ModelBuilder model)
    {
        var builder = model.Entity<Agent>();
        builder.Property(a => a.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(a => a.UpdatedAt).HasDefaultValueSql("now()");
        builder.HasIndex(a => new { a.WorkspaceId, a.Code })
            .IsUnique().HasFilter("deleted_at IS NULL").HasDatabaseName("ux_agent_code_active");
        builder.HasIndex(a => new { a.WorkspaceId, a.OwnerId, a.Code })
            .HasFilter("deleted_at IS NULL").HasDatabaseName("ix_agent_owner_active");
    }
}
