# SQL Baseline

这些脚本是首版 PostgreSQL 结构基线，正式上线前仍需通过 EF Core Migration 或受控数据库迁移工具生成版本化迁移，并在测试环境验证。

## Execution Order

1. 以 PostgreSQL 管理账号运行 `00-bootstrap.sql`。
2. 连接 `agent_platform`，运行 `10-agent-platform.sql`。
3. 连接 `course_platform`，运行 `20-course-platform.sql`。
4. 连接 `vector_service`，确保服务器已安装 pgvector，再运行 `30-vector-service.sql`。

示例：

```powershell
psql -v ON_ERROR_STOP=1 -f .cursor/sql/00-bootstrap.sql postgres
psql -v ON_ERROR_STOP=1 -f .cursor/sql/10-agent-platform.sql agent_platform
psql -v ON_ERROR_STOP=1 -f .cursor/sql/20-course-platform.sql course_platform
psql -v ON_ERROR_STOP=1 -f .cursor/sql/30-vector-service.sql vector_service
```

脚本不会设置运行账号密码。密码或证书必须通过部署环境的 Secret 管理，不得写入仓库。

## Migration Rules

- 不修改已经在任何共享环境执行过的迁移，使用新的递增脚本修正。
- DDL 和数据回填拆分；大表索引按生产环境规则考虑 `CONCURRENTLY`。
- 每次发布记录迁移编号、预计锁表时间、验证查询和回退操作。
- 主键由应用生成 UUIDv7，SQL 不使用随机 UUID 默认值代替。

