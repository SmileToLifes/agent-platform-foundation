-- 初始化身份模块，创建个人空间、身份绑定与登录审计并授予最小运行权限。
-- 目标库 agent_platform，先完成 V1，由 agent_migrator 执行，勿与历史 IAM 基线混用。
-- 验证 iam 下四张业务表及 20261222134040_InitialIdentity。失败回滚，提交后优先回切应用并保留账户数据。
BEGIN;
SET LOCAL lock_timeout = '10s';
DO $guard$
BEGIN
    IF current_database() <> 'agent_platform' OR NOT EXISTS (SELECT FROM pg_roles WHERE rolname='agent_app') THEN
        RAISE EXCEPTION '目标库或运行角色不符合安装前提';
    END IF;
END $guard$;
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'iam') THEN
        CREATE SCHEMA iam;
    END IF;
END $EF$;
-- 身份模块的独立迁移历史。
CREATE TABLE IF NOT EXISTS iam."__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL, -- 迁移编号
    "ProductVersion" character varying(32) NOT NULL, -- EF 版本
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);



DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM iam."__EFMigrationsHistory" WHERE "MigrationId" = '20261222134040_InitialIdentity') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'iam') THEN
            CREATE SCHEMA iam;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM iam."__EFMigrationsHistory" WHERE "MigrationId" = '20261222134040_InitialIdentity') THEN
    -- 身份审计发件箱
    CREATE TABLE iam.outbox (
        id uuid NOT NULL, -- 事件编号
        workspace_id uuid NOT NULL, -- 空间标识
        user_id uuid NOT NULL, -- 操作账号
        action character varying(256) NOT NULL, -- 操作类型
        created_at timestamp with time zone NOT NULL, -- 发生时间UTC
        CONSTRAINT "PK_outbox" PRIMARY KEY (id)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM iam."__EFMigrationsHistory" WHERE "MigrationId" = '20261222134040_InitialIdentity') THEN
    -- 平台账户
    CREATE TABLE iam.user_account (
        id uuid NOT NULL, -- 用户标识
        is_enabled boolean NOT NULL, -- 允许登录
        CONSTRAINT "PK_user_account" PRIMARY KEY (id)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM iam."__EFMigrationsHistory" WHERE "MigrationId" = '20261222134040_InitialIdentity') THEN
    -- 已验证的登录身份
    CREATE TABLE iam.user_identity (
        id uuid NOT NULL, -- 绑定标识
        user_id uuid NOT NULL, -- 平台用户
        provider_code character varying(256) NOT NULL, -- 身份源实例
        external_id character varying(256) NOT NULL, -- 稳定外部标识
        password_hash character varying(1024), -- 仅本地账号有密码摘要
        CONSTRAINT "PK_user_identity" PRIMARY KEY (id),
        CONSTRAINT "FK_user_identity_user_account_user_id" FOREIGN KEY (user_id) REFERENCES iam.user_account (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM iam."__EFMigrationsHistory" WHERE "MigrationId" = '20261222134040_InitialIdentity') THEN
    -- 个人空间
    CREATE TABLE iam.workspace (
        id uuid NOT NULL, -- 空间标识
        owner_id uuid NOT NULL, -- 个人空间所有者
        CONSTRAINT "PK_workspace" PRIMARY KEY (id),
        CONSTRAINT "FK_workspace_user_account_owner_id" FOREIGN KEY (owner_id) REFERENCES iam.user_account (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM iam."__EFMigrationsHistory" WHERE "MigrationId" = '20261222134040_InitialIdentity') THEN
    -- 按空间和时间追溯审计
    CREATE INDEX "IX_outbox_workspace_id_created_at" ON iam.outbox (workspace_id, created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM iam."__EFMigrationsHistory" WHERE "MigrationId" = '20261222134040_InitialIdentity') THEN
    -- 同一身份源的外部标识只绑定一个用户
    CREATE UNIQUE INDEX "IX_user_identity_provider_code_external_id" ON iam.user_identity (provider_code, external_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM iam."__EFMigrationsHistory" WHERE "MigrationId" = '20261222134040_InitialIdentity') THEN
    -- 一个用户每个身份源只绑定一次
    CREATE UNIQUE INDEX "IX_user_identity_user_id_provider_code" ON iam.user_identity (user_id, provider_code);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM iam."__EFMigrationsHistory" WHERE "MigrationId" = '20261222134040_InitialIdentity') THEN
    -- 同一用户只有一个个人空间
    CREATE UNIQUE INDEX "IX_workspace_owner_id" ON iam.workspace (owner_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM iam."__EFMigrationsHistory" WHERE "MigrationId" = '20261222134040_InitialIdentity') THEN
    INSERT INTO iam."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261222134040_InitialIdentity', '10.0.12');
    END IF;
END $EF$;


COMMENT ON TABLE iam.user_account IS '平台账户';
COMMENT ON COLUMN iam.user_account.id IS '用户标识';
COMMENT ON COLUMN iam.user_account.is_enabled IS '允许登录';
COMMENT ON TABLE iam.workspace IS '个人空间';
COMMENT ON COLUMN iam.workspace.id IS '空间标识';
COMMENT ON COLUMN iam.workspace.owner_id IS '个人空间所有者';
COMMENT ON TABLE iam.user_identity IS '已验证的登录身份';
COMMENT ON COLUMN iam.user_identity.id IS '绑定标识';
COMMENT ON COLUMN iam.user_identity.user_id IS '平台用户';
COMMENT ON COLUMN iam.user_identity.provider_code IS '身份源实例';
COMMENT ON COLUMN iam.user_identity.external_id IS '稳定外部标识';
COMMENT ON COLUMN iam.user_identity.password_hash IS '仅本地账号有密码摘要';
COMMENT ON TABLE iam.outbox IS '身份审计发件箱';
COMMENT ON COLUMN iam.outbox.id IS '事件编号';
COMMENT ON COLUMN iam.outbox.workspace_id IS '空间标识';
COMMENT ON COLUMN iam.outbox.user_id IS '操作账号';
COMMENT ON COLUMN iam.outbox.action IS '操作类型';
COMMENT ON COLUMN iam.outbox.created_at IS '发生时间UTC';
-- 账号停用及身份改绑留给受控管理流程，运行账号只查询及新增。
GRANT USAGE ON SCHEMA iam TO agent_app;
GRANT SELECT, INSERT ON iam.user_account, iam.workspace, iam.user_identity TO agent_app;
GRANT INSERT ON iam.outbox TO agent_app;
COMMIT;
