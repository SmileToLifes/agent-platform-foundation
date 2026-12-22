using Database.PostgreSql;
using Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Identity.Migrations.PostgreSql;

/// <summary>统一身份模块的独立迁移架构。</summary>
public sealed class IdentityPostgreSqlProvider : PostgreSqlProvider<IdentityDbContext>
{
    /// <summary>身份模块业务表与迁移历史表所属的数据库模式。</summary>
    protected override string Schema => "iam";

    /// <summary>身份模块沿用通用映射，当前无需额外的 PostgreSQL 约束。</summary>
    /// <param name="model">身份模块的模型构建器。</param>
    protected override void ConfigureModule(ModelBuilder model) { }
}
