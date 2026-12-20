using Dictionaries.Domain.Entities;
using Dictionaries.EntityFrameworkCore;
using Database.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace Dictionaries.Migrations.PostgreSql;

/// <summary>字典模块的 PostgreSQL 约束与迁移入口。</summary>
public sealed class DictionariesPostgreSqlProvider : PostgreSqlProvider<DictionariesDbContext>
{
    /// <inheritdoc />
    protected override string Schema => "dictionaries";

    /// <inheritdoc />
    protected override void ConfigureModule(ModelBuilder model)
    {
        const string valid = "code ~ '^[a-z][a-z0-9_]{0,63}$' AND name ~ '[^[:space:]]' AND row_version > 0";
        model.Entity<DictionaryDefinition>().ToTable(t => t.HasCheckConstraint("ck_definition", valid));
        model.Entity<DictionaryItem>().ToTable(t => t.HasCheckConstraint("ck_item", valid + " AND sort_order >= 0"));
    }
}
