using Database.Abstractions.Options;
using Agents.EntityFrameworkCore;
using Agents.Migrations.PostgreSql;
using Database.EntityFrameworkCore;
using Database.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>验证数据库配置继承、提供程序选择和模块依赖边界。</summary>
public sealed class DatabaseConfigurationTests
{
    /// <summary>验证仅配置旧连接名时沿用 PostgreSQL 模式、命令超时和迁移链。</summary>
    [Fact]
    public void LegacyConnectionUsesDefaultPostgreSqlMapping()
    {
        var configuration = new ConfigurationManager
        {
            ["ConnectionStrings:AgentPlatform"] = "Host=localhost;Database=legacy"
        };
        using var services = new ServiceCollection()
            .AddAgentsPersistence(new DatabaseRegistration<AgentsDbContext>
            {
                Configuration = configuration,
                Providers = [new AgentsPostgreSqlProvider()]
            })
            .BuildServiceProvider();
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        Assert.Equal("legacy", db.Database.GetDbConnection().Database);
        Assert.Equal(30, db.Database.GetCommandTimeout());
        Assert.Equal("agent", db.Model.GetDefaultSchema());
        Assert.Equal("Agents.Migrations.PostgreSql", db.GetService<IMigrationsAssembly>().Assembly.GetName().Name);
        Assert.Contains("20261216142245_InitialAgents", db.Database.GetMigrations());
    }

    /// <summary>验证模块只覆盖指定配置，其他模块仍继承平台默认值。</summary>
    [Fact]
    public void ModuleOverrideOnlyChangesRequestedSettings()
    {
        var configuration = new ConfigurationManager
        {
            ["Database:Default:Provider"] = "Other",
            ["Database:Default:ConnectionStringName"] = "Shared",
            ["Database:Default:CommandTimeout"] = "45",
            ["Database:Modules:Agents:Provider"] = "PostgreSql",
            ["Database:Modules:Agents:ConnectionStringName"] = "Separate",
            ["ConnectionStrings:Separate"] = "Host=localhost;Database=agents_only"
        };
        using var services = new ServiceCollection()
            .AddAgentsPersistence(new DatabaseRegistration<AgentsDbContext>
            {
                Configuration = configuration,
                Providers = [new AgentsPostgreSqlProvider()]
            })
            .BuildServiceProvider();
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AgentsDbContext>();
        Assert.Equal("agents_only", db.Database.GetDbConnection().Database);
        Assert.Equal(45, db.Database.GetCommandTimeout());
        Assert.Equal(new DatabaseOptions { Provider = "Other", ConnectionStringName = "Shared", CommandTimeout = 45, Schema = null },
            DatabaseOptions.Resolve(new DatabaseSettingsRequest { Configuration = configuration, Module = "Runtime" }));
    }

    /// <summary>验证错误的模块选项在服务注册阶段被拒绝。</summary>
    /// <param name="key">受测的模块配置键。</param>
    /// <param name="value">预期注册失败的配置值。</param>
    [Theory]
    [InlineData("Provider", "Unknown")]
    [InlineData("Schema", "different_schema")]
    [InlineData("CommandTimeout", "0")]
    [InlineData("CommandTimeout", "invalid")]
    [InlineData("ConnectionStringName", " ")]
    public void InvalidOverridesFailAtRegistration(string key, string value)
    {
        var configuration = new ConfigurationManager { [$"Database:Modules:Agents:{key}"] = value };
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection()
            .AddAgentsPersistence(new DatabaseRegistration<AgentsDbContext>
            {
                Configuration = configuration,
                Providers = [new AgentsPostgreSqlProvider()]
            }));
    }

    /// <summary>验证通用持久化程序集没有直接引用 PostgreSQL 驱动或适配项目。</summary>
    [Fact]
    public void ModuleDoesNotReferenceVendorAssemblies()
    {
        var references = typeof(AgentsDbContext).Assembly.GetReferencedAssemblies();
        Assert.DoesNotContain(references, a => a.Name!.StartsWith("Npgsql", StringComparison.Ordinal)
            || a.Name.Contains("PostgreSql", StringComparison.OrdinalIgnoreCase));
    }
}
