-- 初始化智能体和模型用量两个模块，包含 EF 迁移历史、索引、中文说明与运行权限。
-- 目标库 agent_platform，要求 agent_migrator 拥有本库。仅用于全新库或原版 V1 重跑。
-- 最后核对两个迁移编号、字段和索引。异常回滚整个事务，提交后按备份恢复，不自动删表。
BEGIN;
SET LOCAL ROLE agent_migrator;
SET LOCAL search_path = pg_catalog;
SET LOCAL lock_timeout = '10s';

-- 防止连接错误、历史基线混用，以及在后续版本上重放初始权限和注释。
DO $guard$
BEGIN
    IF current_database() <> 'agent_platform' OR NOT EXISTS (
        SELECT FROM pg_database WHERE datname = current_database()
        AND pg_get_userbyid(datdba) = current_user AND pg_encoding_to_char(encoding) = 'UTF8'
    ) THEN
        RAISE EXCEPTION 'V1 目标数据库、编码或所有者不匹配';
    END IF;
    IF EXISTS (SELECT FROM pg_namespace WHERE nspname NOT LIKE 'pg!_%' ESCAPE '!'
               AND nspname NOT IN ('public','information_schema','agent','model_gateway'))
       OR EXISTS (SELECT FROM pg_class WHERE relnamespace = 'public'::regnamespace AND relkind IN ('r','p','v','m','f')) THEN
        RAISE EXCEPTION '目标库含其他业务结构，禁止混用现有数据库';
    END IF;
END $guard$;

-- 运行账号仅可连接和使用业务架构，不能创建对象或修改迁移历史。
REVOKE ALL ON DATABASE agent_platform FROM PUBLIC;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT CONNECT ON DATABASE agent_platform TO agent_app;

-- Agents 模块，依据 EF Core 幂等迁移脚本。
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'agent') THEN
        CREATE SCHEMA agent;
    END IF;
END $EF$;
-- 独立记录模块已经应用的迁移，避免重复执行。
CREATE TABLE IF NOT EXISTS agent."__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL, -- 迁移唯一编号
    "ProductVersion" character varying(32) NOT NULL, -- 生成迁移脚本的 EF Core 版本
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);



DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM agent."__EFMigrationsHistory" WHERE "MigrationId" = '20261216142245_InitialAgents') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'agent') THEN
            CREATE SCHEMA agent;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM agent."__EFMigrationsHistory" WHERE "MigrationId" = '20261216142245_InitialAgents') THEN
    -- 智能体主记录，按工作空间隔离，支持软删除和乐观并发。
    CREATE TABLE agent.agent_info (
        id uuid NOT NULL, -- 智能体唯一标识
        workspace_id uuid NOT NULL, -- 所属工作空间
        owner_id uuid, -- 负责人标识
        code character varying(64) NOT NULL, -- 空间内有效智能体的唯一编码
        name character varying(200) NOT NULL, -- 智能体显示名称
        description text, -- 智能体用途说明
        status character varying(32) NOT NULL, -- 智能体当前业务状态
        row_version bigint NOT NULL DEFAULT 1, -- 乐观并发版本号
        created_at timestamp with time zone NOT NULL DEFAULT (now()), -- 创建时间
        updated_at timestamp with time zone NOT NULL DEFAULT (now()), -- 最近更新时间
        deleted_at timestamp with time zone, -- 软删除时间，空值表示未删除
        CONSTRAINT "PK_agent_info" PRIMARY KEY (id)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM agent."__EFMigrationsHistory" WHERE "MigrationId" = '20261216142245_InitialAgents') THEN
    -- 按工作空间和负责人查询未删除智能体。
    CREATE INDEX ix_agent_owner_active ON agent.agent_info (workspace_id, owner_id, code) WHERE deleted_at IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM agent."__EFMigrationsHistory" WHERE "MigrationId" = '20261216142245_InitialAgents') THEN
    -- 限制同一工作空间有效编码唯一。
    CREATE UNIQUE INDEX ux_agent_code_active ON agent.agent_info (workspace_id, code) WHERE deleted_at IS NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM agent."__EFMigrationsHistory" WHERE "MigrationId" = '20261216142245_InitialAgents') THEN
    INSERT INTO agent."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261216142245_InitialAgents', '10.0.12');
    END IF;
END $EF$;

COMMENT ON TABLE agent.agent_info IS '智能体主记录，按工作空间隔离，支持软删除和乐观并发。';
COMMENT ON COLUMN agent.agent_info.id IS '智能体唯一标识';
COMMENT ON COLUMN agent.agent_info.workspace_id IS '所属工作空间';
COMMENT ON COLUMN agent.agent_info.owner_id IS '负责人标识';
COMMENT ON COLUMN agent.agent_info.code IS '空间内有效智能体的唯一编码';
COMMENT ON COLUMN agent.agent_info.name IS '智能体显示名称';
COMMENT ON COLUMN agent.agent_info.description IS '智能体用途说明';
COMMENT ON COLUMN agent.agent_info.status IS '智能体当前业务状态';
COMMENT ON COLUMN agent.agent_info.row_version IS '乐观并发版本号';
COMMENT ON COLUMN agent.agent_info.created_at IS '创建时间（UTC）';
COMMENT ON COLUMN agent.agent_info.updated_at IS '最近更新时间（UTC）';
COMMENT ON COLUMN agent.agent_info.deleted_at IS '软删除时间，空值表示未删除（UTC）';
COMMENT ON TABLE agent."__EFMigrationsHistory" IS 'Agents 模块迁移历史';
COMMENT ON COLUMN agent."__EFMigrationsHistory"."MigrationId" IS '迁移唯一编号';
COMMENT ON COLUMN agent."__EFMigrationsHistory"."ProductVersion" IS 'EF Core 版本';

-- ModelGateway 模块，依据 EF Core 幂等迁移脚本。
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'model_gateway') THEN
        CREATE SCHEMA model_gateway;
    END IF;
END $EF$;
-- 独立记录模块已经应用的迁移，避免重复执行。
CREATE TABLE IF NOT EXISTS model_gateway."__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL, -- 迁移唯一编号
    "ProductVersion" character varying(32) NOT NULL, -- 生成迁移脚本的 EF Core 版本
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);



DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM model_gateway."__EFMigrationsHistory" WHERE "MigrationId" = '20261219143826_InitialModelUsage') THEN
        IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'model_gateway') THEN
            CREATE SCHEMA model_gateway;
        END IF;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM model_gateway."__EFMigrationsHistory" WHERE "MigrationId" = '20261219143826_InitialModelUsage') THEN
    -- 模型调用用量明细，每轮请求一条，按工作空间和调用 ID 去重。
    CREATE TABLE model_gateway.model_call (
        workspace_id uuid NOT NULL, -- 所属工作空间
        call_id uuid NOT NULL, -- 本次模型调用标识，重复上报沿用原值
        execution_id uuid NOT NULL, -- 所属运行实例
        agent_id uuid NOT NULL, -- 智能体标识
        agent_name character varying(256) NOT NULL, -- 调用时智能体名称
        agent_version_id uuid NOT NULL, -- 执行时绑定的智能体版本
        node_id character varying(256) NOT NULL, -- 版本内的大模型节点路径
        node_name character varying(256) NOT NULL, -- 调用时节点名称
        model_id uuid NOT NULL, -- 模型标识
        model_name character varying(256) NOT NULL, -- 调用时模型名称
        model_revision_id uuid NOT NULL, -- 实际绑定的模型修订标识
        started_at timestamp with time zone NOT NULL, -- 模型请求开始时间
        success boolean NOT NULL, -- 请求是否成功，失败或取消为假
        input_tokens bigint, -- 输入 Token 数，空值为未知
        output_tokens bigint, -- 输出 Token 数，空值为未知
        total_tokens bigint, -- 供应商总 Token 数，缺失时由完整的输入与输出相加，无法计算时为空
        CONSTRAINT "PK_model_call" PRIMARY KEY (workspace_id, call_id)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM model_gateway."__EFMigrationsHistory" WHERE "MigrationId" = '20261219143826_InitialModelUsage') THEN
    -- 按工作空间及时间范围汇总智能体用量。
    CREATE INDEX "IX_model_call_workspace_id_agent_id_started_at" ON model_gateway.model_call (workspace_id, agent_id, started_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM model_gateway."__EFMigrationsHistory" WHERE "MigrationId" = '20261219143826_InitialModelUsage') THEN
    -- 按工作空间及时间范围汇总模型用量。
    CREATE INDEX "IX_model_call_workspace_id_model_id_started_at" ON model_gateway.model_call (workspace_id, model_id, started_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM model_gateway."__EFMigrationsHistory" WHERE "MigrationId" = '20261219143826_InitialModelUsage') THEN
    -- 按工作空间及时间范围汇总全部用量。
    CREATE INDEX "IX_model_call_workspace_id_started_at" ON model_gateway.model_call (workspace_id, started_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM model_gateway."__EFMigrationsHistory" WHERE "MigrationId" = '20261219143826_InitialModelUsage') THEN
    INSERT INTO model_gateway."__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261219143826_InitialModelUsage', '10.0.12');
    END IF;
END $EF$;

COMMENT ON TABLE model_gateway.model_call IS '模型调用用量明细，每轮请求一条，按工作空间和调用 ID 去重。';
COMMENT ON COLUMN model_gateway.model_call.workspace_id IS '所属工作空间';
COMMENT ON COLUMN model_gateway.model_call.call_id IS '本次模型调用标识，重复上报沿用原值';
COMMENT ON COLUMN model_gateway.model_call.execution_id IS '所属运行实例';
COMMENT ON COLUMN model_gateway.model_call.agent_id IS '智能体标识';
COMMENT ON COLUMN model_gateway.model_call.agent_name IS '调用时智能体名称';
COMMENT ON COLUMN model_gateway.model_call.agent_version_id IS '执行时绑定的智能体版本';
COMMENT ON COLUMN model_gateway.model_call.node_id IS '版本内的大模型节点路径';
COMMENT ON COLUMN model_gateway.model_call.node_name IS '调用时节点名称';
COMMENT ON COLUMN model_gateway.model_call.model_id IS '模型标识';
COMMENT ON COLUMN model_gateway.model_call.model_name IS '调用时模型名称';
COMMENT ON COLUMN model_gateway.model_call.model_revision_id IS '实际绑定的模型修订标识';
COMMENT ON COLUMN model_gateway.model_call.started_at IS '模型请求开始时间（UTC）';
COMMENT ON COLUMN model_gateway.model_call.success IS '请求是否成功，失败或取消为假';
COMMENT ON COLUMN model_gateway.model_call.input_tokens IS '输入 Token 数，空值为未知';
COMMENT ON COLUMN model_gateway.model_call.output_tokens IS '输出 Token 数，空值为未知';
COMMENT ON COLUMN model_gateway.model_call.total_tokens IS '供应商总 Token 数，缺失时由完整的输入与输出相加，无法计算时为空';
COMMENT ON TABLE model_gateway."__EFMigrationsHistory" IS 'ModelGateway 模块迁移历史';
COMMENT ON COLUMN model_gateway."__EFMigrationsHistory"."MigrationId" IS '迁移唯一编号';
COMMENT ON COLUMN model_gateway."__EFMigrationsHistory"."ProductVersion" IS 'EF Core 版本';

-- 当前 Agents 仓储只读，模型用量仅允许查询和追加。
GRANT USAGE ON SCHEMA agent, model_gateway TO agent_app;
GRANT SELECT ON agent.agent_info TO agent_app;
GRANT SELECT, INSERT ON model_gateway.model_call TO agent_app;

-- 防止已有迁移历史掩盖残缺的表结构和不兼容的后续版本。
DO $verify$
BEGIN
    IF NOT has_table_privilege('agent_app', 'agent.agent_info', 'SELECT')
       OR has_table_privilege('agent_app', 'agent.agent_info', 'INSERT,UPDATE,DELETE,TRUNCATE')
       OR NOT has_table_privilege('agent_app', 'model_gateway.model_call', 'SELECT')
       OR NOT has_table_privilege('agent_app', 'model_gateway.model_call', 'INSERT')
       OR has_table_privilege('agent_app', 'model_gateway.model_call', 'UPDATE,DELETE,TRUNCATE')
       OR has_schema_privilege('agent_app', 'public', 'CREATE')
       OR has_schema_privilege('agent_app', 'agent', 'CREATE')
       OR has_schema_privilege('agent_app', 'model_gateway', 'CREATE')
       OR has_database_privilege('agent_app', current_database(), 'CREATE') THEN
        RAISE EXCEPTION '运行账号权限与 V1 不一致';
    END IF;
    IF (SELECT count(*) FROM agent."__EFMigrationsHistory") <> 1
       OR (SELECT count(*) FROM model_gateway."__EFMigrationsHistory") <> 1
       OR (SELECT count(*) FROM information_schema.columns WHERE table_schema='agent' AND table_name='agent_info') <> 11
       OR (SELECT count(*) FROM information_schema.columns WHERE table_schema='model_gateway' AND table_name='model_call') <> 16
       OR (SELECT count(*) FROM pg_indexes WHERE schemaname='agent' AND tablename='agent_info') <> 3
       OR (SELECT count(*) FROM pg_indexes WHERE schemaname='model_gateway' AND tablename='model_call') <> 4 THEN
        RAISE EXCEPTION '数据库结构与 V1 迁移不一致，终止初始化';
    END IF;
END $verify$;
COMMIT;
