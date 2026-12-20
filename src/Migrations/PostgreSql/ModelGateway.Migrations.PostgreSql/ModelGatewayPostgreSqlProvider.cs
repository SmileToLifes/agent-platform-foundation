using ModelGateway.EntityFrameworkCore;
using Database.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace ModelGateway.Migrations.PostgreSql;

/// <summary>模型网关迁移和历史表仅使用 model_gateway 模式。</summary>
public sealed class ModelGatewayPostgreSqlProvider : PostgreSqlProvider<ModelGatewayDbContext>
{
    /// <inheritdoc />
    protected override string Schema => "model_gateway";

    /// <inheritdoc />
    protected override void ConfigureModule(ModelBuilder model) { }
}
