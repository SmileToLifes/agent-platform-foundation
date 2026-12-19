-- 初始化智能体平台专用 UTF8 数据库，所有者为迁移账号。
-- 连接 postgres，在创建角色后仅对尚不存在的库执行，CREATE DATABASE 必须在事务外单独运行。
-- 验证 pg_database 的所有者和编码。回退前备份并确认库为本次新建且无数据，禁止覆盖存量库。
CREATE DATABASE agent_platform OWNER agent_migrator ENCODING 'UTF8' TEMPLATE template0;
