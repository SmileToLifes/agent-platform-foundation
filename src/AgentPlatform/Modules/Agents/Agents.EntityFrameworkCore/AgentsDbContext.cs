using Agents.Domain;
using Database.EntityFrameworkCore;
using Agents.EntityFrameworkCore.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Agents.EntityFrameworkCore;

/// <summary>管理智能体模块的实体集，先应用通用映射，再应用数据库专属映射。</summary>
/// <param name="options">宿主为智能体上下文准备的数据库选项。</param>
/// <param name="provider">宿主为本模块选择的数据库适配器。</param>
public sealed class AgentsDbContext(DbContextOptions<AgentsDbContext> options,
    IDatabaseProvider<AgentsDbContext> provider) : DbContext(options)
{
    /// <summary>本模块管理的智能体主记录集合。</summary>
    internal DbSet<Agent> Agents => Set<Agent>();

    /// <summary>先配置模块通用列，再应用当前数据库的专用类型、默认值和索引。</summary>
    /// <param name="modelBuilder">当前上下文的模型构建器。</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new AgentConfiguration());
        provider.ConfigureModel(modelBuilder);
    }
}
