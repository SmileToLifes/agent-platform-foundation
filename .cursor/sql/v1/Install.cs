#:package Npgsql@10.0.2
using Npgsql;
using System.Runtime.CompilerServices;

// 仅通过部署环境读取管理员连接，避免命令行参数、日志和仓库泄露密码。
var config = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("AGENT_V1_ADMIN")
    ?? throw new InvalidOperationException("请通过 AGENT_V1_ADMIN 提供数据库管理员连接。"))
{
    Database = "postgres",
    Pooling = false,
    Enlist = false
};
if (string.IsNullOrWhiteSpace(config.Host))
    throw new InvalidOperationException("请明确指定 PostgreSQL 主机。");

await using var admin = new NpgsqlConnection(config.ConnectionString);
await admin.OpenAsync();
// 阻止同一集群上的两个安装进程同时检查和建库，连接释放时自动解锁。
await using var gate = new NpgsqlCommand("SELECT pg_try_advisory_lock(20261219150139)", admin);
if (await gate.ExecuteScalarAsync() is not true)
    throw new InvalidOperationException("已有安装进程正在运行。");

await using var owner = new NpgsqlCommand(
    "SELECT pg_get_userbyid(datdba) FROM pg_database WHERE datname='agent_platform'", admin);
var existing = await owner.ExecuteScalarAsync();
if (existing is not null && existing is not "agent_migrator")
    throw new InvalidOperationException("已存在其他所有者的 agent_platform，禁止覆盖。");

await ExecuteScriptAsync(admin, "00-roles");
if (existing is null)
    await ExecuteScriptAsync(admin, "10-create-database");

config.Database = "agent_platform";
await using var target = new NpgsqlConnection(config.ConnectionString);
await target.OpenAsync();
await ExecuteScriptAsync(target, "20-schema");
Console.WriteLine("agent_platform V1 初始化完成，已验证两个模块的迁移历史和表结构数量。");

/// <summary>相对安装源文件定位固定版本的 SQL，逐个执行，任一失败立即退出。</summary>
/// <param name="connection">已打开的管理库或目标库连接。</param>
/// <param name="step">固定的安装步骤名。</param>
/// <param name="source">编译器提供的安装源文件路径。</param>
static async Task ExecuteScriptAsync(NpgsqlConnection connection, string step,
    [CallerFilePath] string source = "")
{
    var path = Path.Combine(Path.GetDirectoryName(source)!, $"20261219150139-{step}.sql");
    await using var command = new NpgsqlCommand(await File.ReadAllTextAsync(path), connection);
    await command.ExecuteNonQueryAsync();
}
