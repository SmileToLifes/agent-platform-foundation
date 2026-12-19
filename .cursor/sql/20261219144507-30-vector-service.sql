-- 向量服务控制表及存储模式，物理索引按修订版本单独创建。
-- 整理时间（UTC） 20261219144507 · 目标库 vector_service
-- 需预装 pgvector。执行后核对 vector 扩展及 control 下的五张表。
-- 提交前失败时回滚事务。提交后按发布前备份恢复，避免直接删表。
-- 时间字段按 UTC 约定读写。
\set ON_ERROR_STOP on
BEGIN;

CREATE EXTENSION IF NOT EXISTS vector;
CREATE SCHEMA IF NOT EXISTS control AUTHORIZATION vector_app;
CREATE SCHEMA IF NOT EXISTS store AUTHORIZATION vector_app;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;

-- 向量存储后端及其访问配置。
CREATE TABLE IF NOT EXISTS control.backend (
    id uuid PRIMARY KEY, -- 记录主键
    backend_code varchar(64) NOT NULL UNIQUE, -- 向量存储后端编码
    backend_type varchar(32) NOT NULL, -- 向量引擎类型
    endpoint_ref varchar(512), -- 受控的服务端点引用
    secret_ref varchar(512), -- 密钥托管服务中的凭据引用
    config_json jsonb NOT NULL DEFAULT '{}'::jsonb, -- 结构化配置参数
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    CONSTRAINT ck_backend_type CHECK (backend_type IN ('pgvector', 'milvus'))
);

-- 逻辑索引的归属与活动版本路由。
CREATE TABLE IF NOT EXISTS control.logical_index (
    id uuid PRIMARY KEY, -- 记录主键
    index_code varchar(128) NOT NULL, -- 逻辑索引编码
    workspace_id uuid NOT NULL, -- 数据隔离所属工作空间
    knowledge_base_id uuid NOT NULL, -- 所属知识库
    dimension integer NOT NULL CHECK (dimension > 0), -- 向量分量数
    distance_metric varchar(16) NOT NULL, -- 向量距离度量方式
    active_revision varchar(64), -- 当前生效的索引修订号
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    UNIQUE (workspace_id, index_code),
    CONSTRAINT ck_logical_index_metric CHECK (distance_metric IN ('cosine', 'l2', 'inner_product'))
);
-- 在工作空间内按知识库定位逻辑索引。
CREATE INDEX IF NOT EXISTS ix_logical_index_knowledge_base
    ON control.logical_index (workspace_id, knowledge_base_id);

-- 物理索引的版本及构建状态。
CREATE TABLE IF NOT EXISTS control.index_revision (
    id uuid PRIMARY KEY, -- 记录主键
    logical_index_id uuid NOT NULL REFERENCES control.logical_index(id), -- 所属逻辑索引
    revision varchar(64) NOT NULL, -- 索引修订号
    backend_id uuid NOT NULL REFERENCES control.backend(id), -- 承载当前修订的向量后端
    physical_index_name varchar(200) NOT NULL, -- 由服务端分配的物理集合或表名
    embedding_model varchar(200) NOT NULL, -- 生成向量使用的模型名称
    model_version varchar(128) NOT NULL, -- 生成向量使用的模型版本
    status varchar(32) NOT NULL, -- 当前业务状态
    vector_count bigint NOT NULL DEFAULT 0 CHECK (vector_count >= 0), -- 已记录的向量条数
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    activated_at timestamptz, -- 切换为活动版本的时间
    retired_at timestamptz, -- 退出使用的时间
    UNIQUE (logical_index_id, revision),
    UNIQUE (backend_id, physical_index_name)
);

-- 影子索引重建与切换进度。
CREATE TABLE IF NOT EXISTS control.migration_job (
    id uuid PRIMARY KEY, -- 记录主键
    logical_index_id uuid NOT NULL REFERENCES control.logical_index(id), -- 所属逻辑索引
    source_revision varchar(64), -- 迁移起点修订号
    target_revision varchar(64) NOT NULL, -- 迁移目标修订号
    phase varchar(32) NOT NULL, -- 当前迁移阶段
    status varchar(32) NOT NULL, -- 当前业务状态
    checkpoint_json jsonb NOT NULL DEFAULT '{}'::jsonb, -- 中断后恢复迁移所用的检查点
    validation_json jsonb NOT NULL DEFAULT '{}'::jsonb, -- 数量及检索结果的校验记录
    started_at timestamptz, -- 开始执行时间
    finished_at timestamptz, -- 执行结束时间
    created_at timestamptz NOT NULL DEFAULT now() -- 记录创建时间
);
-- 同一逻辑索引仅允许一个未结束的迁移任务。
CREATE UNIQUE INDEX IF NOT EXISTS ux_vector_migration_active
    ON control.migration_job (logical_index_id)
    WHERE status IN ('queued', 'running', 'validating', 'dual_write', 'activating');

-- 向量请求的去重和响应复用记录。
CREATE TABLE IF NOT EXISTS control.idempotency_record (
    caller_id varchar(200) NOT NULL, -- 发起调用的主体标识
    idempotency_key varchar(200) NOT NULL, -- 用于识别重复请求的调用键
    request_hash char(64) NOT NULL, -- 规范化请求内容的摘要
    response_ref text, -- 供重复请求复用的响应引用
    status varchar(32) NOT NULL, -- 当前业务状态
    expires_at timestamptz NOT NULL, -- 失效时间
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    PRIMARY KEY (caller_id, idempotency_key)
);

-- 每个索引修订版使用独立物理表或集合，便于单独设置维度和近似最近邻索引。
-- 以下仅示意生成结构，物理表名必须由服务端生成。
-- CREATE TABLE store.idx_<server_generated_name> (
--   vector_id varchar(200) PRIMARY KEY, -- 向量标识
--   segment_id uuid NOT NULL, -- 来源文档分段
--   embedding vector(1536) NOT NULL, -- 示例向量，1536 维
--   metadata_json jsonb NOT NULL, -- 支持过滤的元数据
--   content_hash char(64) NOT NULL, -- 原始内容摘要
--   updated_at timestamptz NOT NULL DEFAULT now() -- 最近更新时间（UTC）
-- );
-- CREATE INDEX ... USING hnsw (embedding vector_cosine_ops);

COMMIT;

