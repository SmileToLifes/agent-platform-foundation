# 智能体平台数据库 V1

适用于 PostgreSQL 18 新环境，覆盖当前后端两个 DbContext。业务字段见[结构介绍](../结构介绍.md)。课程、向量、工作流执行记录、模型目录等后续模块尚未纳入本版本。无初始用户、模型密钥和演示数据。

## 一次安装

从仓库根目录执行，需要 .NET 10 SDK、可访问的 PostgreSQL 实例以及可还原的 Npgsql 10.0.2。先通过部署环境提供 `AGENT_V1_ADMIN`，值为 Npgsql 管理连接串，明确指定主机、端口和管理员身份。安装程序先连接 postgres 再连接 agent_platform。使用具备建角色、建库及切换到 agent_migrator 权限的管理员，勿将该连接提供给 API。

```powershell
dotnet run --file .cursor/sql/v1/Install.cs
```

新角色未设置密码。使用数据库管理工具的安全密码设置或受管认证配置登录，应用通过 `ConnectionStrings__AgentPlatform` 连接 `agent_platform`，用户为 `agent_app`。应用运行账号有权查询智能体，查询和追加模型用量。DDL 与 EF 迁移由 `agent_migrator` 执行。完成后撤销安装环境中的临时管理员凭据。

## 手工执行顺序

| 步骤 | 连接库 | 执行条件 |
| --- | --- | --- |
| [00 创建角色](20261219150139-00-roles.sql) | postgres | 仅接受新建或本安装程序标记且权限符合要求的角色 |
| [10 创建数据库](20261219150139-10-create-database.sql) | postgres | 仅在数据库不存在时单独执行，开启自动提交 |
| [20 创建结构](20261219150139-20-schema.sql) | agent_platform | 整份脚本在同一连接执行。切换至迁移角色，在一个事务内应用两个模块 |

脚本 20 基于 EF 幂等脚本合并，保留原始迁移 ID，统一事务并增加注释、授权和检查。业务表为 `agent.agent_info` 与 `model_gateway.model_call`。两个模块分别维护 `"__EFMigrationsHistory"`，主键 `MigrationId` 为 varchar(150) 迁移编号，`ProductVersion` 为 varchar(32) EF 版本，均非空。

## 验收与恢复

- 确认两个模块分别记录 `20261216142245_InitialAgents` 与 `20261219143826_InitialModelUsage`，业务表共 27 列、5 个辅助索引和 2 个主键索引。用应用账号启动 API 并检查 `/health/ready`，另行验证模型用量读取。
- 仅用于空库或本版本原样重跑。先检查数据库归属和备份，安装保护只做基本检查，不能识别所有结构漂移。不要与上级目录的历史脚本混用。已部署或已有数据的环境按[迁移指南](../../../src/README.md#数据库与迁移)审核增量。
- 脚本 20 失败时回滚，前两步创建的角色和空库仍保留。修复后可重跑安装程序。提交后回退先停止写入并备份，恢复至独立实例验证后切换连接。只有确认完全空置且无其他依赖时才由管理员清理本次新增的库和角色。
