using Database.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Database.EntityFrameworkCore;

/// <summary>约定一个模块上下文的数据库配置校验、连接设置和模型映射。</summary>
/// <typeparam name="TContext">独占本模块数据模型和迁移历史的上下文类型。</typeparam>
public interface IDatabaseProvider<TContext> where TContext : DbContext
{
    /// <summary>与配置项 Provider 匹配的驱动名称。</summary>
    string Name { get; }

    /// <summary>校验模块设置是否与当前提供程序的迁移约定一致。</summary>
    /// <param name="settings">当前模块解析完成的数据库选项。</param>
    /// <exception cref="InvalidOperationException">模块配置与迁移包不兼容。</exception>
    void Validate(DatabaseOptions settings);

    /// <summary>设置数据库驱动、命令超时、迁移程序集与历史表。</summary>
    /// <param name="options">数据库上下文的配置构建器。</param>
    /// <param name="connectionString">宿主解析出的连接串，未配置时可为空。</param>
    /// <param name="commandTimeout">单条数据库命令的超时秒数。</param>
    void Configure(DbContextOptionsBuilder options, string? connectionString, int commandTimeout);

    /// <summary>在通用模型上追加数据库提供程序专属映射。</summary>
    /// <param name="model">待追加专有映射的模型构建器。</param>
    void ConfigureModel(ModelBuilder model);
}
