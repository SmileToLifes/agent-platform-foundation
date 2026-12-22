using ModelGateway.EntityFrameworkCore;
using Database.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace ModelGateway.Migrations.PostgreSql;

/// <summary>模型网关迁移和历史表仅使用 model_gateway 模式。</summary>
public sealed class ModelGatewayPostgreSqlProvider : PostgreSqlProvider<ModelGatewayDbContext>
{
    /// <summary>模型网关业务表与迁移历史表所属的数据库模式。</summary>
    protected override string Schema => "model_gateway";

    /// <summary>模型调用记录沿用通用映射，当前无需额外的 PostgreSQL 约束。</summary>
    /// <param name="model">模型网关的模型构建器。</param>
    protected override void ConfigureModule(ModelBuilder model) { }
}
