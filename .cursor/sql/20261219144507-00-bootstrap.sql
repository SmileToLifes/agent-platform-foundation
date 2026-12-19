-- 由管理员初始化平台数据库和登录角色，密码通过部署环境另行配置。
-- 整理时间（UTC） 20261219144507 · 目标库 postgres
-- 需管理员权限，在事务外建立角色及数据库。执行后核对数据库归属和连接权限。
-- 回退前核对已有对象并备份，按变更清单恢复原权限和对象，勿删除已有数据。
\set ON_ERROR_STOP on

-- 仅补建缺失的登录角色，保留已有账号配置。
SELECT 'CREATE ROLE agent_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT'
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'agent_app')
\gexec

SELECT 'CREATE ROLE course_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT'
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'course_app')
\gexec

SELECT 'CREATE ROLE vector_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT'
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'vector_app')
\gexec

-- 分库隔离各平台，数据库创建命令在事务外执行。
SELECT 'CREATE DATABASE agent_platform OWNER agent_app ENCODING ''UTF8'' TEMPLATE template0'
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'agent_platform')
\gexec

SELECT 'CREATE DATABASE course_platform OWNER course_app ENCODING ''UTF8'' TEMPLATE template0'
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'course_platform')
\gexec

SELECT 'CREATE DATABASE vector_service OWNER vector_app ENCODING ''UTF8'' TEMPLATE template0'
WHERE NOT EXISTS (SELECT 1 FROM pg_database WHERE datname = 'vector_service')
\gexec

-- 移除公共权限并为对应应用角色设置连接和临时表权限。
REVOKE ALL ON DATABASE agent_platform FROM PUBLIC;
REVOKE ALL ON DATABASE course_platform FROM PUBLIC;
REVOKE ALL ON DATABASE vector_service FROM PUBLIC;
GRANT CONNECT, TEMPORARY ON DATABASE agent_platform TO agent_app;
GRANT CONNECT, TEMPORARY ON DATABASE course_platform TO course_app;
GRANT CONNECT, TEMPORARY ON DATABASE vector_service TO vector_app;

