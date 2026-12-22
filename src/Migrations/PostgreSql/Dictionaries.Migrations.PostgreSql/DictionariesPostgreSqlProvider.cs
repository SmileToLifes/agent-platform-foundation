using Dictionaries.Domain.Entities;
using Dictionaries.EntityFrameworkCore;
using Database.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace Dictionaries.Migrations.PostgreSql;

/// <summary>字典模块的 PostgreSQL 约束与迁移入口。</summary>
public sealed class DictionariesPostgreSqlProvider : PostgreSqlProvider<DictionariesDbContext>
{
    /// <summary>动态字典模块业务表与迁移历史表所属的数据库模式。</summary>
    protected override string Schema => "dictionaries";

    /// <summary>为字典定义和选项添加编码、名称、版本及排序检查约束。</summary>
    /// <param name="model">字典模块的 PostgreSQL 模型构建器。</param>
    protected override void ConfigureModule(ModelBuilder model)
    {
        const string valid = "code ~ '^[a-z][a-z0-9_]{0,63}$' AND name ~ '[^[:space:]]' AND row_version > 0";
        model.Entity<DictionaryDefinition>().ToTable(t => t.HasCheckConstraint("ck_definition", valid));
        model.Entity<DictionaryItem>().ToTable(t => t.HasCheckConstraint("ck_item", valid + " AND sort_order >= 0"));
    }
}
