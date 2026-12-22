# SQL 脚本与数据库结构

首次部署先使用 [V1 安装包](v1/README.md)，再应用[字典增量](../../src/README.md)和[身份迁移及授权](changes/20261222134600-10-identity.sql)。字典模块另按[增量部署说明](../../src/README.md#动态业务字典与部署)执行迁移和运行授权。下方历史基线仅用于追溯。

[结构介绍](结构介绍.md) 逐表列出字段名称、类型、长度或精度、含义和注释。正式后端部署见[模块迁移命令](../../src/README.md#数据库与迁移)，不要向同一数据库同时应用历史基线和正式迁移。

## 每次变更的维护步骤

先同步[数据库设计方案](../../docs/02-PostgreSQL数据结构设计.md)的对应章节、进度与变更记录。以下步骤适用于 SQL 或实际结构变更。

1. SQL 使用 UTC 时间戳和两位执行序号，例如 `20261219144507-10-agent-platform.sql`。本批时间为历史脚本整理时间。脚本首行说明用途，表前和列尾保留中文注释。同步更新执行顺序和引用。
2. 根目录存放历史基线，按现有格式一行一列。后续增量放在 `changes/` 下。正式结构随 EF 迁移更新快照，并在 [生成器](generate_dictionary.py) 的 `MEANINGS` 中维护中文含义。
3. 从仓库根目录使用 Python 3.10 或更高版本执行以下命令，将生成的文档与数据库改动一起提交。

```powershell
python .cursor/sql/generate_dictionary.py
python .cursor/sql/generate_dictionary.py --check
```

检查命令只读。生成器读取当前 PostgreSQL 快照和基线建表格式。子目录脚本仅列入清单，不自动推演增量 DDL。若有快照以外的结构变更或新语法，须同步扩展生成器并核对实际表结构。人工复核字段含义、约束、索引、回退方案及脚本链接。

## 历史基线

这些脚本是首版 PostgreSQL 结构基线，正式上线前仍需通过 EF Core Migration 或受控数据库迁移工具生成版本化迁移，并在测试环境验证。

### 执行顺序

1. 以 PostgreSQL 管理账号运行 `20261219144507-00-bootstrap.sql`。
2. 连接 `agent_platform`，运行 `20261219144507-10-agent-platform.sql`。
3. 连接 `course_platform`，运行 `20261219144507-20-course-platform.sql`。
4. 连接 `vector_service`，确保服务器已安装 pgvector，再运行 `20261219144507-30-vector-service.sql`。

示例：

```powershell
psql -v ON_ERROR_STOP=1 -f .cursor/sql/20261219144507-00-bootstrap.sql postgres
psql -v ON_ERROR_STOP=1 -f .cursor/sql/20261219144507-10-agent-platform.sql agent_platform
psql -v ON_ERROR_STOP=1 -f .cursor/sql/20261219144507-20-course-platform.sql course_platform
psql -v ON_ERROR_STOP=1 -f .cursor/sql/20261219144507-30-vector-service.sql vector_service
```

脚本不会设置运行账号密码。密码或证书必须通过部署环境的 Secret 管理，不得写入仓库。

### 迁移规则

- 不修改已经在任何共享环境执行过的迁移，使用新的递增脚本修正。
- DDL 和数据回填拆分；大表索引按生产环境规则考虑 `CONCURRENTLY`。
- 每次发布记录迁移编号、预计锁表时间、验证查询和回退操作。
- 主键由应用生成 UUIDv7，SQL 不使用随机 UUID 默认值代替。
