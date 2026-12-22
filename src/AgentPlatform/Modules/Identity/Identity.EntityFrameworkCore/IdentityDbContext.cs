using Identity.Domain.Entities;
using Database.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Identity.EntityFrameworkCore;

/// <summary>统一身份与个人空间的独立存储。</summary>
public sealed class IdentityDbContext : DbContext
{
    /// <summary>模块数据库适配器。</summary>
    private readonly IDatabaseProvider<IdentityDbContext> _provider;

    /// <summary>初始化身份存储。</summary>
    /// <param name="options">连接选项。</param>
    /// <param name="provider">映射适配器。</param>
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options, IDatabaseProvider<IdentityDbContext> provider)
        : base(options) => _provider = provider;

    /// <summary>配置账号、身份绑定、个人空间及审计事件的关系与唯一约束。</summary>
    /// <param name="model">身份模块模型构建器。</param>
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<UserAccount>(b =>
        {
            b.ToTable("user_account");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.IsEnabled).HasColumnName("is_enabled");

        });
        model.Entity<PersonalWorkspace>(b =>
        {
            b.ToTable("workspace");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.OwnerId).HasColumnName("owner_id");
            b.HasIndex(x => x.OwnerId).IsUnique();
            b.HasOne<UserAccount>().WithOne().HasForeignKey<PersonalWorkspace>(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<UserIdentity>(b =>
        {
            b.ToTable("user_identity");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.UserId).HasColumnName("user_id");
            b.Property(x => x.ProviderCode).HasColumnName("provider_code").HasMaxLength(256);
            b.Property(x => x.ExternalId).HasColumnName("external_id").HasMaxLength(256);
            b.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(1024);
            b.HasIndex(x => new { x.ProviderCode, x.ExternalId }).IsUnique();
            b.HasIndex(x => new { x.UserId, x.ProviderCode }).IsUnique();
            b.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<IdentityEvent>(b =>
        {
            b.ToTable("outbox");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.WorkspaceId).HasColumnName("workspace_id");
            b.Property(x => x.UserId).HasColumnName("user_id");
            b.Property(x => x.Action).HasColumnName("action").HasMaxLength(256);
            b.Property(x => x.CreatedAt).HasColumnName("created_at");
            b.HasIndex(x => new { x.WorkspaceId, x.CreatedAt });
        });
        _provider.ConfigureModel(model);
    }
}
