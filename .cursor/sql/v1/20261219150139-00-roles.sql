-- 创建智能体平台迁移和运行角色，不设置密码，凭据由部署环境注入。
-- 目标库 postgres，需管理员权限。仅限新集群或重跑本版本，拒绝复用其他项目的同名角色。
-- 验证两个角色无集群管理权限。回退时仅在无依赖、无其他用途后清理本次新建角色。
DO $roles$
DECLARE
    role_name text;
BEGIN
    FOREACH role_name IN ARRAY ARRAY['agent_migrator', 'agent_app'] LOOP
        IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = role_name) THEN
            EXECUTE format('CREATE ROLE %I LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT', role_name);
            EXECUTE format('COMMENT ON ROLE %I IS %L', role_name, 'agent_platform v1 / ' || role_name);
        ELSIF NOT EXISTS (
            SELECT FROM pg_roles r
            WHERE r.rolname = role_name AND r.rolcanlogin
              AND NOT (r.rolsuper OR r.rolcreatedb OR r.rolcreaterole OR r.rolreplication OR r.rolbypassrls)
              AND shobj_description(r.oid, 'pg_authid') = 'agent_platform v1 / ' || role_name
              AND NOT EXISTS (SELECT FROM pg_auth_members WHERE member = r.oid)
        ) THEN
            RAISE EXCEPTION '角色 % 已存在且与 V1 权限或来源不符，请先核对', role_name;
        END IF;
    END LOOP;
END $roles$;
