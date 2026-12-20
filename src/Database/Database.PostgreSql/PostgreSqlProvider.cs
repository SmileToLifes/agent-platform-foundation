using Database.EntityFrameworkCore.Options;
using Database.Abstractions.Options;
using Database.Abstractions.Constants;
using Database.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Database.PostgreSql;

/// <summary>绑定 PostgreSQL 驱动、模块迁移程序集和独立迁移历史表。</summary>
/// <typeparam name="TContext">独占本模块数据模型和迁移历史的上下文类型。</typeparam>
public abstract class PostgreSqlProvider<TContext> : IDatabaseProvider<TContext>
    where TContext : DbContext
{
    /// <summary>模块独占的数据库模式。</summary>
    protected abstract string Schema { get; }

    /// <summary>与配置项 Provider 匹配的驱动名称。</summary>
    public string Name => DatabaseProviders.PostgreSql;

    /// <summary>校验模块设置是否与当前提供程序的迁移约定一致。</summary>
    /// <param name="settings">当前模块解析完成的数据库选项。</param>
    /// <exception cref="InvalidOperationException">模块配置与迁移包不兼容。</exception>
    public void Validate(DatabaseOptions settings)
    {
        if (settings.Schema is not null && settings.Schema != Schema)
            throw new InvalidOperationException(
                $"{typeof(TContext).Name} migrations require PostgreSQL schema '{Schema}'.");
    }

    /// <summary>设置数据库驱动、命令超时、迁移程序集与历史表。</summary>
    /// <param name="request">构建器、连接及超时配置。</param>
    public void Configure(DatabaseConnectionOptions request) =>
        request.Builder.UseNpgsql(request.ConnectionString, pg => pg
            .CommandTimeout(request.CommandTimeout)
            .MigrationsAssembly(GetType().Assembly.GetName().Name)
            .MigrationsHistoryTable("__EFMigrationsHistory", Schema));

    /// <summary>在通用模型上追加数据库提供程序专属映射。</summary>
    /// <param name="model">待追加专有映射的模型构建器。</param>
    public void ConfigureModel(ModelBuilder model)
    {
        model.HasDefaultSchema(Schema);
        ConfigureModule(model);
    }

    /// <summary>为指定业务模块补充 PostgreSQL 专属映射。</summary>
    /// <param name="model">待追加专有映射的模型构建器。</param>
    protected abstract void ConfigureModule(ModelBuilder model);
}
