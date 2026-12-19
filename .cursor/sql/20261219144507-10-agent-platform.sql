-- 智能体平台历史结构基线，正式迁移以各模块迁移包为准。
-- 整理时间（UTC） 20261219144507 · 目标库 agent_platform
-- 仅供历史结构核对，禁止与正式 EF 迁移混用。执行后核对七个业务架构及约束。
-- 提交前失败时回滚事务。提交后按发布前备份恢复，避免直接删表。
-- 时间字段按 UTC 约定读写。
\set ON_ERROR_STOP on
BEGIN;

CREATE SCHEMA IF NOT EXISTS iam AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS agent AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS workflow AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS knowledge AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS runtime AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS openapi AUTHORIZATION agent_app;
CREATE SCHEMA IF NOT EXISTS audit AUTHORIZATION agent_app;
REVOKE CREATE ON SCHEMA public FROM PUBLIC;

-- 平台用户及外部身份映射。
CREATE TABLE IF NOT EXISTS iam.user_account (
    id uuid PRIMARY KEY, -- 记录主键
    external_id varchar(128) NOT NULL UNIQUE, -- 对接系统的原始标识
    username varchar(128) NOT NULL, -- 登录用户名
    display_name varchar(200) NOT NULL, -- 界面显示名称
    email varchar(320), -- 联系邮箱
    status varchar(32) NOT NULL, -- 当前业务状态
    last_login_at timestamptz, -- 最近登录时间
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    deleted_at timestamptz, -- 软删除时间，空值表示未删除
    CONSTRAINT ck_user_status CHECK (status IN ('active', 'disabled', 'locked'))
);

-- 工作空间及其所有者。
CREATE TABLE IF NOT EXISTS iam.workspace (
    id uuid PRIMARY KEY, -- 记录主键
    code varchar(64) NOT NULL, -- 业务编码
    name varchar(200) NOT NULL, -- 显示名称
    owner_id uuid REFERENCES iam.user_account(id), -- 所有者账号标识
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    deleted_at timestamptz, -- 软删除时间，空值表示未删除
    CONSTRAINT ck_workspace_status CHECK (status IN ('active', 'disabled', 'archived'))
);
-- 软删除后允许复用编码。
CREATE UNIQUE INDEX IF NOT EXISTS ux_workspace_code_active
    ON iam.workspace (code) WHERE deleted_at IS NULL;

-- 工作空间成员与角色。
CREATE TABLE IF NOT EXISTS iam.workspace_member (
    id uuid PRIMARY KEY, -- 记录主键
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id), -- 数据隔离所属工作空间
    user_id uuid NOT NULL REFERENCES iam.user_account(id), -- 关联用户标识
    role_code varchar(64) NOT NULL, -- 成员角色编码
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    UNIQUE (workspace_id, user_id, role_code)
);

-- 模型服务端点及凭据引用。
CREATE TABLE IF NOT EXISTS agent.model_provider (
    id uuid PRIMARY KEY, -- 记录主键
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id), -- 数据隔离所属工作空间
    code varchar(64) NOT NULL, -- 工作空间内的业务编码
    name varchar(200) NOT NULL, -- 显示名称
    provider_type varchar(64) NOT NULL, -- 模型提供商接口类型
    base_url text NOT NULL, -- 模型服务基础地址
    secret_ref varchar(512) NOT NULL, -- 密钥托管服务中的凭据引用
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    deleted_at timestamptz -- 软删除时间，空值表示未删除
);
-- 软删除后允许复用编码。
CREATE UNIQUE INDEX IF NOT EXISTS ux_model_provider_code_active
    ON agent.model_provider (workspace_id, code) WHERE deleted_at IS NULL;

-- 提供商模型目录。
CREATE TABLE IF NOT EXISTS agent.model (
    id uuid PRIMARY KEY, -- 记录主键
    provider_id uuid NOT NULL REFERENCES agent.model_provider(id), -- 所属模型提供商
    model_code varchar(128) NOT NULL, -- 提供商使用的模型编码
    name varchar(200) NOT NULL, -- 显示名称
    model_type varchar(32) NOT NULL, -- 模型用途分类
    context_length integer, -- 模型上下文长度上限（令牌数）
    dimension integer, -- 向量分量数
    config_json jsonb NOT NULL DEFAULT '{}'::jsonb, -- 结构化配置参数
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    UNIQUE (provider_id, model_code),
    CONSTRAINT ck_model_type CHECK (model_type IN ('chat', 'embedding', 'rerank')),
    CONSTRAINT ck_model_config_object CHECK (jsonb_typeof(config_json) = 'object')
);

-- 智能体基本信息。
CREATE TABLE IF NOT EXISTS agent.agent_info (
    id uuid PRIMARY KEY, -- 记录主键
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id), -- 数据隔离所属工作空间
    code varchar(64) NOT NULL, -- 工作空间内的业务编码
    name varchar(200) NOT NULL, -- 显示名称
    description text, -- 业务说明
    owner_id uuid REFERENCES iam.user_account(id), -- 所有者账号标识
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    deleted_at timestamptz -- 软删除时间，空值表示未删除
);
-- 软删除后允许复用编码。
CREATE UNIQUE INDEX IF NOT EXISTS ux_agent_code_active
    ON agent.agent_info (workspace_id, code) WHERE deleted_at IS NULL;

-- 每个智能体当前可编辑的草稿。
CREATE TABLE IF NOT EXISTS agent.agent_draft (
    agent_id uuid PRIMARY KEY REFERENCES agent.agent_info(id) ON DELETE CASCADE, -- 所属智能体
    config_json jsonb NOT NULL, -- 结构化配置参数
    input_schema jsonb NOT NULL, -- 输入参数结构约束
    output_schema jsonb NOT NULL, -- 输出结果结构约束
    content_hash char(64) NOT NULL, -- 用于识别内容变化的摘要
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    updated_by uuid REFERENCES iam.user_account(id), -- 最后修改人
    updated_at timestamptz NOT NULL DEFAULT now() -- 最近更新时间
);

-- 智能体不可变版本。
CREATE TABLE IF NOT EXISTS agent.agent_version (
    id uuid PRIMARY KEY, -- 记录主键
    agent_id uuid NOT NULL REFERENCES agent.agent_info(id), -- 所属智能体
    version_no varchar(32) NOT NULL, -- 对外展示的版本号
    config_json jsonb NOT NULL, -- 结构化配置参数
    input_schema jsonb NOT NULL, -- 输入参数结构约束
    output_schema jsonb NOT NULL, -- 输出结果结构约束
    content_hash char(64) NOT NULL, -- 用于识别内容变化的摘要
    created_by uuid REFERENCES iam.user_account(id), -- 创建人标识
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    UNIQUE (agent_id, version_no)
);

-- 快速定位工作流的主记录。
CREATE TABLE IF NOT EXISTS workflow.workflow_info (
    id uuid PRIMARY KEY, -- 记录主键
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id), -- 数据隔离所属工作空间
    code varchar(64) NOT NULL, -- 工作空间内的业务编码
    name varchar(200) NOT NULL, -- 显示名称
    description text, -- 业务说明
    owner_id uuid REFERENCES iam.user_account(id), -- 所有者账号标识
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    deleted_at timestamptz -- 软删除时间，空值表示未删除
);
-- 软删除后允许复用编码。
CREATE UNIQUE INDEX IF NOT EXISTS ux_workflow_code_active
    ON workflow.workflow_info (workspace_id, code) WHERE deleted_at IS NULL;

-- 工作流当前可编辑定义。
CREATE TABLE IF NOT EXISTS workflow.workflow_draft (
    workflow_id uuid PRIMARY KEY REFERENCES workflow.workflow_info(id) ON DELETE CASCADE, -- 所属工作流
    definition_json jsonb NOT NULL, -- 节点及连线的工作流定义
    content_hash char(64) NOT NULL, -- 用于识别内容变化的摘要
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    updated_by uuid REFERENCES iam.user_account(id), -- 最后修改人
    updated_at timestamptz NOT NULL DEFAULT now() -- 最近更新时间
);

-- 按版本冻结的工作流定义。
CREATE TABLE IF NOT EXISTS workflow.workflow_version (
    id uuid PRIMARY KEY, -- 记录主键
    workflow_id uuid NOT NULL REFERENCES workflow.workflow_info(id), -- 所属工作流
    version_no varchar(32) NOT NULL, -- 对外展示的版本号
    schema_version varchar(16) NOT NULL, -- 工作流定义格式版本
    definition_json jsonb NOT NULL, -- 节点及连线的工作流定义
    input_schema jsonb NOT NULL, -- 输入参数结构约束
    output_schema jsonb NOT NULL, -- 输出结果结构约束
    content_hash char(64) NOT NULL, -- 用于识别内容变化的摘要
    created_by uuid REFERENCES iam.user_account(id), -- 创建人标识
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    UNIQUE (workflow_id, version_no)
);

-- 知识库及文档处理策略。
CREATE TABLE IF NOT EXISTS knowledge.knowledge_base (
    id uuid PRIMARY KEY, -- 记录主键
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id), -- 数据隔离所属工作空间
    code varchar(64) NOT NULL, -- 工作空间内的业务编码
    name varchar(200) NOT NULL, -- 显示名称
    embedding_model_id uuid NOT NULL REFERENCES agent.model(id), -- 分段向量化所用模型
    dimension integer NOT NULL CHECK (dimension > 0), -- 向量分量数
    chunk_policy_json jsonb NOT NULL DEFAULT '{}'::jsonb, -- 文档切分策略及参数
    active_index_id uuid, -- 当前使用的逻辑索引
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    row_version bigint NOT NULL DEFAULT 1, -- 乐观并发校验版本
    deleted_at timestamptz -- 软删除时间，空值表示未删除
);
-- 软删除后允许复用编码。
CREATE UNIQUE INDEX IF NOT EXISTS ux_knowledge_base_code_active
    ON knowledge.knowledge_base (workspace_id, code) WHERE deleted_at IS NULL;

-- 待解析和建立索引的知识文档。
CREATE TABLE IF NOT EXISTS knowledge.document (
    id uuid PRIMARY KEY, -- 记录主键
    knowledge_base_id uuid NOT NULL REFERENCES knowledge.knowledge_base(id), -- 所属知识库
    title varchar(500) NOT NULL, -- 文档标题
    object_key text NOT NULL, -- 存储桶内的对象键
    sha256 char(64) NOT NULL, -- 文件内容的SHA-256摘要
    mime_type varchar(255) NOT NULL, -- 文件媒体类型
    parse_status varchar(32) NOT NULL, -- 文档解析状态
    indexing_status varchar(32) NOT NULL, -- 向量索引构建状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    deleted_at timestamptz -- 软删除时间，空值表示未删除
);
-- 按知识库及索引状态查找最近文档。
CREATE INDEX IF NOT EXISTS ix_document_base_status
    ON knowledge.document (knowledge_base_id, indexing_status, created_at DESC);

-- 文档切分后的正文与元数据。
CREATE TABLE IF NOT EXISTS knowledge.segment (
    id uuid PRIMARY KEY, -- 记录主键
    document_id uuid NOT NULL REFERENCES knowledge.document(id), -- 所属文档
    segment_no integer NOT NULL CHECK (segment_no >= 0), -- 分段在文档中的序号
    content text NOT NULL, -- 分段正文
    token_count integer CHECK (token_count >= 0), -- 分段包含的令牌数
    metadata_json jsonb NOT NULL DEFAULT '{}'::jsonb, -- 过滤和展示所用元数据
    content_hash char(64) NOT NULL, -- 用于识别内容变化的摘要
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    UNIQUE (document_id, segment_no)
);

-- 知识库侧的逻辑索引引用。
CREATE TABLE IF NOT EXISTS knowledge.vector_index (
    id uuid PRIMARY KEY, -- 记录主键
    knowledge_base_id uuid NOT NULL REFERENCES knowledge.knowledge_base(id), -- 所属知识库
    index_code varchar(128) NOT NULL, -- 逻辑索引编码
    embedding_model_id uuid NOT NULL REFERENCES agent.model(id), -- 分段向量化所用模型
    model_version varchar(128) NOT NULL, -- 生成向量使用的模型版本
    dimension integer NOT NULL CHECK (dimension > 0), -- 向量分量数
    distance_metric varchar(16) NOT NULL, -- 向量距离度量方式
    active_revision varchar(64), -- 当前生效的索引修订号
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    UNIQUE (knowledge_base_id, index_code),
    CONSTRAINT ck_vector_distance CHECK (distance_metric IN ('cosine', 'l2', 'inner_product'))
);
ALTER TABLE knowledge.knowledge_base
    DROP CONSTRAINT IF EXISTS fk_knowledge_base_active_index;
ALTER TABLE knowledge.knowledge_base
    ADD CONSTRAINT fk_knowledge_base_active_index FOREIGN KEY (active_index_id)
    REFERENCES knowledge.vector_index(id);

-- 分段与已写入向量的对应关系。
CREATE TABLE IF NOT EXISTS knowledge.vector_record (
    id uuid PRIMARY KEY, -- 记录主键
    vector_index_id uuid NOT NULL REFERENCES knowledge.vector_index(id), -- 所属逻辑向量索引
    segment_id uuid NOT NULL REFERENCES knowledge.segment(id), -- 关联的文档分段
    vector_id varchar(200) NOT NULL, -- 存储后端中的稳定向量标识
    content_hash char(64) NOT NULL, -- 用于识别内容变化的摘要
    indexed_revision varchar(64) NOT NULL, -- 已完成写入的索引修订号
    status varchar(32) NOT NULL, -- 当前业务状态
    updated_at timestamptz NOT NULL DEFAULT now(), -- 最近更新时间
    UNIQUE (vector_index_id, segment_id),
    UNIQUE (vector_id)
);

-- 统一执行入口的请求与结果。
CREATE TABLE IF NOT EXISTS runtime.execution (
    id uuid PRIMARY KEY, -- 记录主键
    execution_id varchar(128) NOT NULL UNIQUE, -- 用于对外查询的执行标识
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id), -- 数据隔离所属工作空间
    source_type varchar(32) NOT NULL, -- 执行或发布对象的类型
    source_version_id uuid NOT NULL, -- 绑定的不可变源版本
    caller_type varchar(32) NOT NULL, -- 调用主体类别
    caller_id uuid, -- 发起调用的主体标识
    request_id varchar(200), -- 请求跟踪标识
    request_hash char(64), -- 规范化请求内容的摘要
    status varchar(32) NOT NULL, -- 当前业务状态
    input_json jsonb NOT NULL, -- 本次执行的输入参数
    output_ref text, -- 执行结果的存储引用
    started_at timestamptz, -- 开始执行时间
    finished_at timestamptz, -- 执行结束时间
    created_at timestamptz NOT NULL DEFAULT now() -- 记录创建时间
);
-- 旧版幂等键仅覆盖调用方与请求标识均非空的记录，目标约束见数据设计第 3.7 节。
CREATE UNIQUE INDEX IF NOT EXISTS ux_execution_idempotency
    ON runtime.execution (caller_id, source_type, source_version_id, request_id)
    WHERE caller_id IS NOT NULL AND request_id IS NOT NULL;
-- 按工作空间倒序查看执行记录。
CREATE INDEX IF NOT EXISTS ix_execution_workspace_created
    ON runtime.execution (workspace_id, created_at DESC);

-- 由后台进程领取的可恢复任务。
CREATE TABLE IF NOT EXISTS runtime.workflow_task (
    id uuid PRIMARY KEY, -- 记录主键
    execution_id uuid NOT NULL REFERENCES runtime.execution(id), -- 关联执行记录的内部主键
    node_instance_path varchar(1000), -- 区分循环和分支的节点实例路径
    task_type varchar(64) NOT NULL, -- 后台任务类别
    status varchar(32) NOT NULL, -- 当前业务状态
    available_at timestamptz NOT NULL DEFAULT now(), -- 允许领取任务的最早时间
    lease_until timestamptz, -- 当前租约失效时间
    lease_owner varchar(200), -- 持有租约的工作进程标识
    fencing_token bigint NOT NULL DEFAULT 0, -- 每次领取递增的令牌，用于拒绝旧进程回写
    attempt_count integer NOT NULL DEFAULT 0, -- 已尝试的次数
    max_attempts integer NOT NULL DEFAULT 3, -- 允许尝试的总次数
    payload_json jsonb NOT NULL, -- 待处理的结构化载荷
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now() -- 最近更新时间
);
-- 仅扫描允许领取或重试的任务。
CREATE INDEX IF NOT EXISTS ix_workflow_task_ready
    ON runtime.workflow_task (available_at, id)
    WHERE status IN ('queued', 'retry');

-- 随本地事务落库的待发布事件。
CREATE TABLE IF NOT EXISTS runtime.outbox (
    id uuid PRIMARY KEY, -- 记录主键
    aggregate_type varchar(100) NOT NULL, -- 产生事件的聚合类型
    aggregate_id varchar(200) NOT NULL, -- 产生事件的聚合标识
    event_type varchar(200) NOT NULL, -- 事件类别
    payload_json jsonb NOT NULL, -- 待处理的结构化载荷
    status varchar(32) NOT NULL DEFAULT 'pending', -- 当前业务状态
    attempt_count integer NOT NULL DEFAULT 0, -- 已尝试的次数
    next_attempt_at timestamptz NOT NULL DEFAULT now(), -- 下次允许重试的时间
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    published_at timestamptz -- 发布完成时间
);
-- 按下次尝试时间扫描待投递事件。
CREATE INDEX IF NOT EXISTS ix_outbox_pending
    ON runtime.outbox (next_attempt_at, id) WHERE status = 'pending';

-- 消费者已处理消息及结果摘要。
CREATE TABLE IF NOT EXISTS runtime.inbox (
    consumer varchar(200) NOT NULL, -- 消费者名称
    message_id varchar(200) NOT NULL, -- 用于消费去重的消息标识
    processed_at timestamptz NOT NULL DEFAULT now(), -- 消费完成时间
    result_hash char(64), -- 已处理结果的摘要
    PRIMARY KEY (consumer, message_id)
);

-- 对外服务入口及默认版本。
CREATE TABLE IF NOT EXISTS openapi.publish_service (
    id uuid PRIMARY KEY, -- 记录主键
    workspace_id uuid NOT NULL REFERENCES iam.workspace(id), -- 数据隔离所属工作空间
    service_code varchar(128) NOT NULL UNIQUE, -- 对外服务编码
    name varchar(200) NOT NULL, -- 显示名称
    source_type varchar(32) NOT NULL, -- 执行或发布对象的类型
    source_id uuid NOT NULL, -- 绑定的源资源标识
    default_version_id uuid, -- 默认路由指向的发布版本
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now() -- 最近更新时间
);

-- 发布版本与源版本的绑定关系。
CREATE TABLE IF NOT EXISTS openapi.publish_version (
    id uuid PRIMARY KEY, -- 记录主键
    publish_id uuid NOT NULL REFERENCES openapi.publish_service(id), -- 所属发布服务
    version_no varchar(32) NOT NULL, -- 对外展示的版本号
    source_version_id uuid NOT NULL, -- 绑定的不可变源版本
    input_schema jsonb NOT NULL, -- 输入参数结构约束
    output_schema jsonb NOT NULL, -- 输出结果结构约束
    config_snapshot jsonb NOT NULL, -- 发布时冻结的配置快照
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    UNIQUE (publish_id, version_no)
);
ALTER TABLE openapi.publish_service
    DROP CONSTRAINT IF EXISTS fk_publish_default_version;
ALTER TABLE openapi.publish_service
    ADD CONSTRAINT fk_publish_default_version FOREIGN KEY (default_version_id)
    REFERENCES openapi.publish_version(id);

-- 外部调用应用及其负责人。
CREATE TABLE IF NOT EXISTS openapi.application (
    id uuid PRIMARY KEY, -- 记录主键
    app_code varchar(64) NOT NULL UNIQUE, -- 外部应用编码
    name varchar(200) NOT NULL, -- 显示名称
    owner_name varchar(200) NOT NULL, -- 应用负责人姓名
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    updated_at timestamptz NOT NULL DEFAULT now() -- 最近更新时间
);

-- 外部应用的凭据校验与撤销记录。
CREATE TABLE IF NOT EXISTS openapi.application_credential (
    id uuid PRIMARY KEY, -- 记录主键
    app_id uuid NOT NULL REFERENCES openapi.application(id), -- 外部应用标识
    credential_type varchar(32) NOT NULL, -- 应用凭据类型
    key_prefix varchar(32) NOT NULL UNIQUE, -- 用于定位凭据的非敏感前缀
    secret_hash text NOT NULL, -- 校验密钥使用的哈希值
    expires_at timestamptz, -- 失效时间
    revoked_at timestamptz, -- 人工撤销时间
    created_at timestamptz NOT NULL DEFAULT now() -- 记录创建时间
);

-- 应用对各发布渠道的访问授权。
CREATE TABLE IF NOT EXISTS openapi.application_grant (
    id uuid PRIMARY KEY, -- 记录主键
    app_id uuid NOT NULL REFERENCES openapi.application(id), -- 外部应用标识
    publish_id uuid NOT NULL REFERENCES openapi.publish_service(id), -- 所属发布服务
    publish_version_id uuid REFERENCES openapi.publish_version(id), -- 授权覆盖的发布版本
    channel varchar(32) NOT NULL, -- 对外调用渠道
    scope_json jsonb NOT NULL DEFAULT '{}'::jsonb, -- 获准执行的操作和范围
    status varchar(32) NOT NULL, -- 当前业务状态
    created_at timestamptz NOT NULL DEFAULT now(), -- 记录创建时间
    UNIQUE NULLS NOT DISTINCT (app_id, publish_id, publish_version_id, channel)
);

-- 工作空间内的操作审计记录。
CREATE TABLE IF NOT EXISTS audit.operation_log (
    id uuid PRIMARY KEY, -- 记录主键
    workspace_id uuid, -- 数据隔离所属工作空间
    actor_type varchar(32) NOT NULL, -- 操作主体类型
    actor_id varchar(200), -- 操作主体标识
    action varchar(200) NOT NULL, -- 审计操作名称
    resource_type varchar(100) NOT NULL, -- 操作对象类型
    resource_id varchar(200), -- 关联资源标识
    trace_id varchar(128), -- 调用链跟踪标识
    result varchar(32) NOT NULL, -- 操作结果
    detail_json jsonb NOT NULL DEFAULT '{}'::jsonb, -- 脱敏后的操作详情
    created_at timestamptz NOT NULL DEFAULT now() -- 记录创建时间
);
-- 按工作空间追溯最近操作。
CREATE INDEX IF NOT EXISTS ix_audit_workspace_created
    ON audit.operation_log (workspace_id, created_at DESC);

COMMIT;

