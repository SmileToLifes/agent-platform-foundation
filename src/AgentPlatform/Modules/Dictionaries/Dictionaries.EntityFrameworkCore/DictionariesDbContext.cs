using Dictionaries.Domain.Entities;
using Database.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Dictionaries.EntityFrameworkCore;

/// <summary>管理字典、字典项和事务内审计事件。</summary>
public sealed class DictionariesDbContext : DbContext
{
    /// <summary>数据库提供程序。</summary>
    private readonly IDatabaseProvider<DictionariesDbContext> _provider;

    /// <summary>创建模块上下文。</summary>
    /// <param name="options">连接配置。</param>
    /// <param name="provider">当前数据库映射。</param>
    public DictionariesDbContext(DbContextOptions<DictionariesDbContext> options,
        IDatabaseProvider<DictionariesDbContext> provider) : base(options) => _provider = provider;

    /// <summary>配置字典定义、选项及事务发件箱的字段、约束和索引。</summary>
    /// <param name="modelBuilder">字典模块模型构建器。</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var definitions = modelBuilder.Entity<DictionaryDefinition>();
        definitions.ToTable("dictionary_definition");
        definitions.HasKey(x => x.Id);
        definitions.Property(x => x.Id).HasColumnName("id");
        definitions.Property(x => x.WorkspaceId).HasColumnName("workspace_id");
        definitions.Property(x => x.Code).HasColumnName("code").HasMaxLength(64);
        definitions.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
        definitions.Property(x => x.Description).HasColumnName("description").HasMaxLength(512);
        definitions.Property(x => x.IsEnabled).HasColumnName("is_enabled").HasDefaultValue(true).HasSentinel(true);
        definitions.Property(x => x.RowVersion).HasColumnName("row_version").IsConcurrencyToken().HasDefaultValue(1L);
        definitions.Property(x => x.CreatedAt).HasColumnName("created_at");
        definitions.Property(x => x.CreatedBy).HasColumnName("created_by");
        definitions.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        definitions.Property(x => x.UpdatedBy).HasColumnName("updated_by");

        var items = modelBuilder.Entity<DictionaryItem>();
        items.ToTable("dictionary_item");
        items.HasKey(x => x.Id);
        items.Property(x => x.Id).HasColumnName("id");
        items.Property(x => x.WorkspaceId).HasColumnName("workspace_id");
        items.Property(x => x.Code).HasColumnName("code").HasMaxLength(64);
        items.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
        items.Property(x => x.Description).HasColumnName("description").HasMaxLength(512);
        items.Property(x => x.IsEnabled).HasColumnName("is_enabled").HasDefaultValue(true).HasSentinel(true);
        items.Property(x => x.RowVersion).HasColumnName("row_version").IsConcurrencyToken().HasDefaultValue(1L);
        items.Property(x => x.CreatedAt).HasColumnName("created_at");
        items.Property(x => x.CreatedBy).HasColumnName("created_by");
        items.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        items.Property(x => x.UpdatedBy).HasColumnName("updated_by");
        items.Property(x => x.DictionaryId).HasColumnName("dictionary_id");
        items.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);

        var events = modelBuilder.Entity<DictionaryOutbox>();
        events.ToTable("outbox");
        events.HasKey(x => x.Id);
        events.Property(x => x.Id).HasColumnName("id");
        events.Property(x => x.WorkspaceId).HasColumnName("workspace_id");
        events.Property(x => x.ActorId).HasColumnName("actor_id");
        events.Property(x => x.CreatedAt).HasColumnName("created_at");
        events.Property(x => x.Payload).HasColumnName("payload");
        events.Property(x => x.PublishedAt).HasColumnName("published_at");

        definitions.HasAlternateKey(x => new { x.WorkspaceId, x.Id });
        definitions.HasIndex(x => new { x.WorkspaceId, x.Code }).IsUnique();
        items.HasIndex(x => new { x.WorkspaceId, x.DictionaryId, x.Code }).IsUnique();
        items.HasIndex(x => new { x.WorkspaceId, x.DictionaryId, x.IsEnabled, x.SortOrder, x.Code });
        items.HasOne<DictionaryDefinition>().WithMany()
            .HasPrincipalKey(x => new { x.WorkspaceId, x.Id })
            .HasForeignKey(x => new { x.WorkspaceId, x.DictionaryId }).OnDelete(DeleteBehavior.Restrict);
        events.HasIndex(x => new { x.WorkspaceId, x.PublishedAt, x.CreatedAt });
        _provider.ConfigureModel(modelBuilder);
    }
}
