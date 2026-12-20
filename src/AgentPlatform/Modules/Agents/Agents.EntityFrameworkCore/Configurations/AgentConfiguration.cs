using Agents.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Agents.EntityFrameworkCore.Configurations;

/// <summary>定义智能体主表的通用列、长度限制和乐观并发标记。</summary>
internal sealed class AgentConfiguration : IEntityTypeConfiguration<Agent>
{
    /// <summary>映射智能体主表和行版本，保留数据库默认值与过滤索引供适配器配置。</summary>
    /// <param name="builder">智能体主表的实体映射构建器。</param>
    public void Configure(EntityTypeBuilder<Agent> builder)
    {
        builder.ToTable("agent_info");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(a => a.WorkspaceId).HasColumnName("workspace_id");
        builder.Property(a => a.OwnerId).HasColumnName("owner_id");
        builder.Property(a => a.Code).HasColumnName("code").HasMaxLength(64);
        builder.Property(a => a.Name).HasColumnName("name").HasMaxLength(200);
        builder.Property(a => a.Description).HasColumnName("description");
        builder.Property(a => a.Status).HasColumnName("status").HasMaxLength(32);
        builder.Property(a => a.RowVersion).HasColumnName("row_version").HasDefaultValue(1L).IsConcurrencyToken();
        builder.Property(a => a.CreatedAt).HasColumnName("created_at");
        builder.Property(a => a.UpdatedAt).HasColumnName("updated_at");
        builder.Property(a => a.DeletedAt).HasColumnName("deleted_at");
    }
}
