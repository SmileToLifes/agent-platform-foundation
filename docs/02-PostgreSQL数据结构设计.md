# 数据库设计方案

本文是仓库唯一的数据库设计主文档。现有结构以 EF 迁移和快照为准，目标设计在完成迁移与验证后再标为已实现。逐字段类型、长度和注释见[结构介绍](../.cursor/sql/结构介绍.md)，执行步骤见[迁移指南](../src/README.md#数据库与迁移)。

## 当前进度

| 状态 | 模块 | 表与边界 |
|---|---|---|
| 已有迁移 · V1 | Agents | `agent.agent_info` 保存智能体基本信息 |
| 已有迁移 · V1 | ModelGateway | `model_gateway.model_call` 记录模型、智能体、版本与节点的调用用量 |
| 已有增量迁移 | Dictionaries | `dictionaries.dictionary_definition`、`dictionary_item`、`outbox` 保存字典定义、选项与待发布事件 |
| 已有增量迁移 | Identity | `iam.user_account`、`iam.user_identity`、`iam.workspace`、`iam.outbox` 支持人员登录与个人空间。组织、团队与授权仍待评审 |
| 后续设计 | 模型与智能体 | [§3.2](#32-模型与智能体) 补齐供应商、模型修订、草稿、发布版本及资源依赖 |

### 变更记录

| 日期 | 本次更新 | 迁移与兼容性 |
|---|---|---|
| 2026-12-22 | 新增 Identity 首期，四个模块合计 9 张业务表、71 个字段 | [20261222134040_InitialIdentity 及授权](../.cursor/sql/changes/20261222134600-10-identity.sql)。不导入旧身份，不覆盖已有空间 ID |
| 2026-12-22 | 核对三个模块的 5 张表，补充个人、团队、组织空间及共享授权方案 | 仅设计评审，无新增 DDL。保留已有工作空间 ID 与调用归属 |

每次数据库变化都在本文更新相应章节和进度，并在记录顶部追加日期、涉及模块、变化及迁移影响。规划和已落地结构分开说明，同一主题在原章节修订。

## 1. 数据库部署方式

本文的类型、索引与 SQL 示例适用于 PostgreSQL。其他引擎按[实施方案第 2.4 节](01-技术选型与实施方案.md)独立适配。业务语义与物理存储的对应关系如下。

| 必须保持的语义 | PostgreSQL 实现 | 其他引擎验证重点 |
|---|---|---|
| 主键和时间 | UUID、timestamptz、now() | Guid 往返、UTC 精度、数据库时钟与租约边界 |
| 配置和快照 | jsonb | JSON 或文本映射，摘要按应用规范化内容计算 |
| 未删除记录编码唯一 | 带条件的唯一索引 | 并发写入仅一方成功、删除后可复用编码 |
| 幂等与任务领取 | 唯一约束、行锁、SKIP LOCKED | 原子竞争、事务回滚、领取公平性和死锁恢复 |

Agents 使用 [PostgreSQL 迁移包](../src/Migrations/PostgreSql/Agents.Migrations.PostgreSql/Migrations)，沿用 `agent."__EFMigrationsHistory"` 和 `20261216142245_InitialAgents`。仅移动程序集无需重建表。已执行旧 SQL 但没有 EF 历史记录的库，须先比对实际结构并准备增量基线。其他数据库使用各自的迁移历史，禁止复制 PostgreSQL 历史行来跳过建表。

[V1 初始化脚本](../.cursor/sql/v1/README.md) 仅覆盖 Agents 和 ModelGateway。新环境还需按[开发指南](../src/README.md)应用字典模块迁移 `20261219153606_InitialDictionaries` 及[运行授权脚本](../.cursor/sql/changes/20261219154447-10-dictionary-grants.sql)。

按[实施方案](01-技术选型与实施方案.md)分阶段建库。P0 只需 `agent_platform`，接入向量服务时增加 `vector_service`，课程平台恢复建设后再启用 `course_platform`。三库可共用 PostgreSQL 18 集群，各自使用独立账号。下表为目标布局。

| 数据库 | 登录角色 | 业务内容 | 扩展 |
|---|---|---|---|
| `agent_platform` | `agent_app` | 模型、智能体、工作流、知识库元数据、开放调用 | `pgcrypto`（按需） |
| `course_platform` | `course_app` | 课程、资源、审核、学习和统计 | `pgcrypto`（按需） |
| `vector_service` | `vector_app` | 向量服务路由、索引版本；首期 pgvector 物理数据 | `vector` |

禁止应用账号拥有 `SUPERUSER`、`CREATEDB`、`CREATEROLE` 和公共 Schema 建表权限。生产迁移使用单独的 migration role，运行账号只拥有所需表的 DML 权限。两套业务应用不得建立跨库外部表或直接跨库读写；只有 Vector Service 持有 `vector_service` 数据库权限，知识库模块通过内部 API 访问。

```text
PostgreSQL cluster
├── agent_platform
│   ├── iam
│   ├── dictionaries
│   ├── agent
│   ├── model_gateway
│   ├── publishing
│   ├── workflow
│   ├── knowledge
│   ├── integration
│   ├── openapi
│   ├── runtime
│   └── audit
├── course_platform
    ├── iam
    ├── course
    ├── resource
    ├── learning
    ├── integration
│   └── audit
└── vector_service
    ├── control                  # 后端、逻辑索引、版本和迁移状态
    └── store                    # pgvector 首期物理向量数据
```

## 2. 通用字段和约定

### 2.1 基础字段

业务主表统一包含：

```sql
id           uuid        primary key, -- 应用侧 UUIDv7
created_at   timestamptz not null,
created_by   uuid        null,
updated_at   timestamptz not null,
updated_by   uuid        null,
row_version  bigint      not null default 1,
deleted_at   timestamptz null
```

- `row_version` 用于乐观锁，更新语句必须带旧版本条件并原子加一。
- 代码、状态使用小写稳定值，例如 `draft/published/disabled`；业务状态不使用 PostgreSQL ENUM，以便无停机演进。
- 金额使用 `numeric`，文件大小使用 `bigint`，比例使用 `numeric(7,6)`，时间统一 `timestamptz`。
- 可查询的稳定字段建普通列；扩展配置、Schema、DSL 使用 `jsonb`。不要把状态、归属、外键藏进 JSONB。
- `metadata jsonb` 只存非关键扩展数据；需要频繁过滤的 JSON 路径应提升为列或建立表达式索引。
- 外部文件使用 `object_key`，不保存长期公开 URL；下载时按权限签发短期 URL。
- 密钥不存明文。API Key 保存 `key_prefix + secret_hash`；需要调用第三方的密钥保存 `secret_ref`。

### 2.2 租户与隔离

- 智能体平台所有资源表带 `workspace_id`。
- 课程平台管理数据带 `org_id`，面向学生的数据还应通过 `course_member` 或发布范围过滤。
- 唯一约束通常包含隔离键，例如 `unique(workspace_id, code)`。
- 服务层强制对象级鉴权；可对高风险表增加 PostgreSQL RLS 作为纵深防御，但不能让 RLS 成为唯一授权实现。

### 2.3 动态业务字典

智能体平台已提供独立 EF 迁移和[管理接口](../src/README.md#动态业务字典与部署)，另有模块专用 outbox 表。V1 安装包保持原样，课程平台按需实施。业务字典管理可配置选项，与记录数据库字段说明的 `.cursor/sql/结构介绍.md` 分开维护。两平台按需分别部署 Dictionaries 模块及 `dictionaries` Schema。下文以智能体平台为例，课程平台将所有 `workspace_id` 替换为 `org_id`，每张表只有一个非空隔离键。首版按租户初始化，不使用空租户表示全局数据。

两表均含 §2.1 的主键、审计时间、操作人及版本字段。禁用代替删除，省略 `deleted_at`。下列字段除注明可空外均为 NOT NULL。

| 表 | 字段 | PostgreSQL 类型及默认值 | 业务含义 |
|---|---|---|---|
| 两表共有 | workspace_id | uuid | 从认证上下文取得的工作空间 |
| 两表共有 | code | varchar(64) | 定义表为字典编码，项表为选项编码，创建后不可修改 |
| 两表共有 | name | varchar(128) | 可改的显示名称，去除首尾空白后非空 |
| 两表共有 | description | varchar(512)，可空 | 定义的用途或选项的业务含义 |
| 两表共有 | is_enabled | boolean DEFAULT true | 启用标记，父级关闭时所有项均不可新选 |
| dictionary_item | dictionary_id | uuid | 所属字典定义，创建后不能换父级 |
| dictionary_item | sort_order | integer DEFAULT 0 | 非负，越小越靠前，同值按 code 升序 |

**约束与读取**

- `dictionaries.dictionary_definition` 唯一键为 `(workspace_id, code)`，另建 `UNIQUE (workspace_id, id)` 供复合外键引用。
- `dictionaries.dictionary_item` 唯一键为 `(workspace_id, dictionary_id, code)`，复合外键 `(workspace_id, dictionary_id)` 引用定义表 `(workspace_id, id)`，删除受限。选项查询索引为 `(workspace_id, dictionary_id, is_enabled, sort_order, code)`。
- 两级 code 均匹配 `^[a-z][a-z0-9_]{0,63}$`。数据库与应用同时校验格式、名称和排序。停用仍占用编码。语义变更需新建项并停用旧项，禁止复用原码。定义停用不批量覆盖子项开关，重新启用后只恢复原本启用的项。
- 业务字段约定所属字典，数据列保存项 code，例为 `category_code` 对应 `tool_category`。多选按业务模型保存多条关联或不可变快照中的编码列表。跨模块不建外键，按租户和字典批量调用契约，禁止逐行查表。

**示例与生命周期**

字典定义 `tool_category` 的名称为“工具分类”，含义为“按用途筛选可发现的工具”。以下两项归属同一个定义。

| name | sort_order | code | description |
|---|---:|---|---|
| 学习进度 | 10 | learning_progress | 查询学习完成情况 |
| 教学 | 20 | teaching | 辅助教学活动 |

1. 读取选项仅返回父子均启用的项。新建、改选和新发布由服务端校验全部编码，越权、未知、停用或校验服务不可用时拒绝写入。无关字段更新可保留旧值。校验按请求时点生效，跨模块不共享写事务。
2. 历史读取允许解析停用项并标注停用。需准确还原当时名称的发布记录在所属业务快照中保存 code 和当时名称。未解析到名称时显示原码并告警。停用分类只限制新选择，紧急阻断工具使用实时权限和撤销机制。
3. 管理接口区分读取和维护权限。更新检查 row_version，冲突返回 409。变更记录操作人、时间及变更前后值，事务内写本模块 Outbox。首版直接读取，未来缓存必须按平台、租户、字典编码隔离并支持失效，写入校验读取权威数据。
4. 迁移前逐租户清点原名称和编码，人工核对重名、孤立值和歧义。先初始化定义与项，再同步切换登记数据和新策略。旧发布快照保持原样，按版本保留只读映射，禁止用当前显示名推断旧权限。验证新旧候选集一致后切换，回退时恢复旧读取路径并保留映射。

## 3. 智能体平台表

当前 EF 结构和历史基线的逐字段说明见[数据库结构介绍](../.cursor/sql/结构介绍.md)。

以下为目标结构。[历史 SQL](../.cursor/sql/20261219144507-10-agent-platform.sql) 仍含跨模块外键、旧模型表和可空幂等字段。迁移前逐表核对归属，检查空键、重复键和孤立引用，异常数据单独处理并留存核对结果。跨模块关系仅表示逻辑引用，模块内保留外键。各模块独立迁移，参照 `runtime.outbox` 在各自 Schema 内建发件表，禁止共用 Runtime 的写事务。

### 3.1 IAM 与工作空间

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
**已实现的首期子集**　`iam.user_account` 保存平台 ID 和启用状态，`iam.user_identity` 按身份源与外部 ID 唯一，并限制每个用户每个源最多一个身份。仅本地账号保存密码摘要。首次登录原子创建账号、绑定、唯一个人空间和审计事件。绑定需在近期登录会话中验证目标身份，禁止合并已有账号。停用用户后，下一请求复核会话并拒绝访问。审计发件箱当前只记录成功登录、创建和绑定，不含凭据，投递及保留策略待配置。

先部署 V1，再执行上述身份增量及独立字典增量。已有业务数据须先核对账号和空间映射，自动创建的个人空间不接管历史资源。若已存在历史 iam 表，先比对结构并另编迁移。当前 `workspace.owner_id` 唯一，支持团队前需先回填空间类型，再将唯一范围收窄到个人空间。

**以下为目标设计**　表中完整字段和其余成员、角色、组织、授权关系尚待实施。首期按单学校部署设计，工作空间是资源隔离单位。若需要单实例服务多个独立学校，实施前须确定租户边界，并复核身份源、个人空间、角色、字典和资源授权的唯一范围。

#### 空间归属与人员变动

| 工作空间 | 创建与归属 | 成员与退出 |
|---|---|---|
| 个人 | 首次登录按用户幂等创建，保留一个个人空间 | 仅本人可加入。停用时冻结访问，保留数据等待按校方政策处置 |
| 团队 | 创建人任首任负责人，资源归团队空间 | 通过邀请加入。负责人退出前须移交，异常离职由授权管理员指定接任人并留痕 |
| 组织 | 绑定一个学校、学院或部门，一个组织可有多个空间 | 按明确的同步范围或授权加入。调岗撤销原同步资格，保留团队和组织资产 |

组织表达行政归属，成员关系表达空间访问资格。加入学院不自动授予全部下属空间权限。空间类型决定创建和退出行为，由领域规则校验。可配置展示分类沿用 §2.3 的两表字典。

#### 表与关系

校内人员优先通过 CAS 登录，亦可启用 OIDC、AD 目录或独立本地登录，按身份源和稳定外部 ID 映射内部用户。更换登录名不更改业务归属，禁止仅凭同名或邮箱自动合并身份。外部应用走独立客户端认证。下表省略通用审计列，模块内的成员、角色和授权关系需校验归属。

| 表 | 核心字段 | 约束与用途 |
|---|---|---|
| `iam.user_account` | `id, username, display_name, email, status, last_login_at` | 平台用户主键稳定，停用后拒绝访问 |
| `iam.user_identity` | `user_id, provider_code, external_id, external_username, status` | 身份源实例与外部 ID 组合唯一，一个用户可绑定多个身份 |
| `iam.organization` | `external_id, parent_id, name, path, status` | 外部组织 ID 唯一，组织树禁止循环 |
| `iam.organization_member` | `organization_id, user_id, status` | 组织与用户组合唯一，支持兼岗 |
| `iam.workspace` | `code, name, workspace_type, owner_id, organization_id, status` | 编码唯一，负责人必须是有效成员。个人空间按所有者唯一，组织空间必须绑定组织 |
| `iam.workspace_member` | `id, workspace_id, user_id, status` | 空间与用户组合唯一，角色另表维护 |
| `iam.workspace_invitation` | `workspace_id, invitee_id, invited_by, token_hash, expires_at, status` | 只保存令牌摘要，限定受邀人、单次使用及有效期 |
| `iam.role` | `id, code, name, scope_type` | 作用域与编码组合唯一，区分平台和空间角色模板 |
| `iam.permission` | `code, name, scope_type` | 权限码唯一，须与应用实际支持的操作匹配 |
| `iam.role_permission` | `role_id, permission_code` | 组合主键，检查作用域兼容 |
| `iam.user_role` | `user_id, role_id` | 组合主键，仅关联平台角色 |
| `iam.workspace_member_role` | `workspace_id, member_id, role_id` | 组合唯一，成员必须属于本空间，仅关联空间角色 |
| `iam.resource_grant` | `workspace_id, resource_type, resource_id, resource_version_id, subject_type, subject_id, action, expires_at, revoked_at, granted_by` | 空间指资源归属方，按资源与授权对象双向索引。同一资源、版本范围、对象和动作只保留一条未撤销授权，空版本需显式纳入唯一性判断 |

#### 权限与共享

1. 服务端从可信会话取得用户，切换空间时校验账号、空间和成员是否有效。请求头传入的空间 ID 仅作选择。后台任务也要携带已验证的空间及调用主体。
2. 平台管理员负责账号、空间、额度及汇总治理。默认无权查看私人对话、文档或提示词。紧急访问须单独批准，限定资源和时间，并审计操作。凭据只允许通过受控引用使用。
3. 资源默认私有。空间角色授予操作范围，资源所有权、空间可见性或显式授权决定具体可访问对象。跨空间只开放已授权的具体操作，禁止借此枚举来源空间。由资源所属模块通过应用契约校验，禁止跨模块联表。
4. 共享可授予用户、空间或组织。使用只允许调用，引用绑定已发布版本，复制生成独立资源。复制前单独检查依赖，不复制凭据与原授权。撤销后新的调用和引用应被拒绝，已有独立副本按目标空间管理。

**跨空间示例**　教务处向学院空间授权使用选课助手。学院成员可调用助手，不能读取教务处的提示词或知识库原文。现有 `model_call.workspace_id` 继续记录资源归属，后续按需增加调用人、调用空间与计费空间。费用承担规则确认前不自动扣减跨空间额度。

#### 实施前确认与验收

- 确认学校身份源稳定标识、组织同步范围、团队创建审批、个人空间冻结保留期、跨空间扣费以及是否需要多学校共用实例。
- 上线前盘点现有智能体、字典和模型调用中的空间 ID，逐一映射到 IAM。孤立或冲突记录单独核对，禁止统一归入默认空间。
- 验证并发首次登录只创建一个个人空间、同一用户在不同空间权限独立、邀请不可重放、成员退出后失权、撤销共享后新调用失败，以及管理员无额外授权时无法读取私人内容。

### 3.2 模型与智能体

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
| `model_gateway.model_provider` | `workspace_id, code, name, provider_type, base_url, secret_ref, status` | `(workspace_id,code)` 唯一；URL 需安全校验 |
| `model_gateway.model` | `provider_id, model_code, name, model_type, context_length, dimension, config_json, status` | `(provider_id,model_code)` 唯一 |
| `model_gateway.model_revision` | `workspace_id, model_id, revision, provider_model_ref, config_json, content_hash` | `(model_id,revision)` 唯一，配置不可变，不含凭证明文 |
| `agent.agent_info` | `workspace_id, code, name, description, owner_id, status` | `(workspace_id,code)` 唯一 |
| `agent.agent_draft` | `agent_id, config_json, input_schema, output_schema, row_version` | `agent_id` 主键，一份当前草稿 |
| `agent.agent_version` | `agent_id, version_no, config_json, input_schema, output_schema, content_hash` | `(agent_id,version_no)` 唯一；生成后不可更新 |
| `agent.agent_dependency` | `agent_version_id, resource_type, resource_id, resource_version_id` | 防止删除仍被版本引用的资源 |
| `model_gateway.model_call` | `workspace_id, call_id, execution_id, agent_id, agent_name, agent_version_id, node_id, node_name, model_id, model_name, model_revision_id, started_at, success, input_tokens, output_tokens, total_tokens` | 主键 `(workspace_id,call_id)` 防止重复上报。按工作空间和 UTC 开始时间建立索引，另建带模型 ID 或智能体 ID 的时间索引。名称为调用时快照，Token 可空。执行结果复用由运行时负责 |

`agent_version.config_json` 保存提示词、模型参数和上下文策略，但知识库、工具、子工作流等依赖同时写入 `agent_dependency`，便于引用检查、权限校验和影响分析。

### 3.3 工作流定义

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
| `workflow.workflow_info` | `workspace_id, code, name, description, owner_id, status` | `(workspace_id,code)` 唯一 |
| `workflow.workflow_draft` | `workflow_id, definition_json, content_hash, row_version, updated_by` | `workflow_id` 主键；乐观锁 |
| `workflow.workflow_version` | `workflow_id, version_no, schema_version, definition_json, input_schema, output_schema, content_hash` | `(workflow_id,version_no)` 唯一；不可变 |
| `workflow.node_type` | `type_code, type_version, category, executor_key, config_schema, input_schema, output_schema, ui_schema, status` | `(type_code,type_version)` 唯一 |
| `workflow.debug_snapshot` | `workflow_id, definition_json, content_hash, expires_at` | 按 `expires_at` 清理 |
| `workflow.template` | `workspace_id, name, definition_json, status` | 模板复制后形成独立草稿 |
| `workflow.environment` | `workspace_id, name, value_json, status` | `(workspace_id,name)` 唯一，不存秘密 |
| `workflow.secret_ref` | `workspace_id, name, provider_type, secret_ref, status` | `(workspace_id,name)` 唯一 |

DSL 顶层结构：

```json
{
  "schemaVersion": "1.0",
  "inputs": [{"name": "question", "type": "string", "required": true}],
  "outputs": [{"name": "answer", "type": "string", "value": "${llm.text}"}],
  "nodes": [
    {"id": "start", "type": "start", "typeVersion": "1.0.0", "config": {}},
    {"id": "llm", "type": "llm", "typeVersion": "1.0.0", "config": {"prompt": "${start.question}"}},
    {"id": "end", "type": "end", "typeVersion": "1.0.0", "config": {}}
  ],
  "edges": [
    {"id": "e1", "source": "start", "sourcePort": "out", "target": "llm", "targetPort": "in"},
    {"id": "e2", "source": "llm", "sourcePort": "out", "target": "end", "targetPort": "in"}
  ],
  "ui": {"nodes": {"start": {"x": 80, "y": 160}, "llm": {"x": 320, "y": 160}}}
}
```

发布前后端都要校验，但后端是最终权威：节点类型/版本存在、端口合法、普通环路禁止、引用可达且类型兼容、必填配置完整、开始/结束节点满足约束、子流程无递归、循环有次数和时间上限。

### 3.4 工作流运行与可靠任务

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
| `runtime.execution` | `execution_id, workspace_id, source_type, source_version_id, caller_type, caller_id, idempotency_key, request_hash, request_id, config_snapshot, model_revision_id, status, cancel_requested_at, input_json, output_json, output_ref, started_at, finished_at` | `execution_id` 唯一；调用方幂等唯一键 |
| `runtime.workflow_run` | `execution_id, workflow_id, workflow_version_id, debug_snapshot_id, status, input_json, output_json` | 正式版本/调试快照二选一 |
| `runtime.node_run` | `run_id, node_id, instance_path, status, input_ref, output_ref, elapsed_ms` | `(run_id,instance_path)` 唯一 |
| `runtime.node_attempt` | `node_run_id, attempt_no, status, error_code, error_message, started_at, finished_at` | `(node_run_id,attempt_no)` 唯一 |
| `runtime.edge_state` | `run_id, edge_instance_path, state` | `(run_id,edge_instance_path)` 唯一 |
| `runtime.run_event` | `run_id, seq, event_type, node_run_id, payload_json` | `(run_id,seq)` 唯一；断线补读 |
| `runtime.checkpoint` | `run_id, revision, state_json` | `(run_id,revision)` 唯一 |
| `runtime.workflow_task` | `execution_id, run_id, node_run_id, task_type, status, available_at, lease_until, lease_owner, fencing_token, attempt_count, max_attempts, call_id, dispatched_at` | `execution_id` 引用 `runtime.execution.id`，单次模型任务无需工作流和节点记录 |
| `runtime.variable_snapshot` | `run_id, scope_path, variable_key, value_ref, revision` | `(run_id,scope_path,variable_key,revision)` 唯一 |
| `runtime.artifact` | `run_id, node_run_id, object_key, sha256, size_bytes, expires_at` | 大值/文件移至对象存储 |
| `runtime.outbox` | `aggregate_type, aggregate_id, event_type, payload_json, status, next_attempt_at, attempt_count` | 待发布部分索引 |
| `runtime.inbox` | `consumer, message_id, processed_at, result_hash` | `(consumer,message_id)` 唯一，消费者去重 |

P0 在 `runtime.execution` 本行落实幂等约束（见 3.7），小结果直接存 `output_json`。对外返回 `execution_id`，模块内部任务关联用 UUID 主键 `id`。单次执行只允许一个初始模型任务，可对 `execution_id` 建 `task_type = 'agent_once'` 的部分唯一索引。工作流专属表在阶段 3 按需引入。

任务领取示例（批量上限按空闲并发槽位调整）：

```sql
SELECT id
FROM runtime.workflow_task
WHERE status IN ('queued', 'retry') AND available_at <= now()
  AND attempt_count < max_attempts
ORDER BY available_at, id
FOR UPDATE SKIP LOCKED
LIMIT 20;
```

同一事务内将任务改为 `running`，设置租约持有者和到期时间，递增 `attempt_count` 与 `fencing_token`，提交后才可派发。续租、派发标记和结果提交均校验任务 ID、运行态、持有者、令牌及 `lease_until > clock_timestamp()`。派发前另查取消标记，和取消操作按相同顺序锁定执行与任务。

对 `running` 建 `(lease_until,id)` 部分索引。回收器锁定后复查过期条件，按实施方案 4.5 区分未派发、已派发和结果未知。超过尝试上限的任务不得留在可领取队列。仅启用 RabbitMQ 时投递唤醒消息，轮询仍可独立推进。

### 3.5 知识库与向量服务

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
| `knowledge.knowledge_base` | `workspace_id, code, name, embedding_model_id, dimension, chunk_policy_json, active_index_id, status` | `(workspace_id,code)` 唯一 |
| `knowledge.document` | `knowledge_base_id, title, object_key, sha256, mime_type, parse_status, indexing_status` | 同知识库可按摘要防重复 |
| `knowledge.document_version` | `document_id, version_no, object_key, sha256, parser_version, status` | `(document_id,version_no)` 唯一 |
| `knowledge.segment` | `document_version_id, segment_no, content, token_count, metadata_json` | `(document_version_id,segment_no)` 唯一；全文索引可选 |
| `knowledge.vector_index` | `knowledge_base_id, index_code, embedding_model_id, model_version, dimension, distance_metric, active_revision, status` | `(knowledge_base_id,index_code)` 唯一；只保存逻辑索引信息 |
| `knowledge.vector_record` | `vector_index_id, segment_id, vector_id, content_hash, indexed_revision, status` | `(vector_index_id,segment_id)`、`vector_id` 唯一；不保存向量值 |
| `knowledge.index_job` | `vector_index_id, document_version_id, job_type, target_revision, status, attempt_count, error_code` | 待处理任务索引 |

`agent_platform` 只保存分段事实、逻辑索引和 vectorId 映射，不保存向量值，也不直接连接 pgvector/Milvus。第一版建议在知识库创建时锁定 Embedding 模型、模型版本、维度和距离算法；更换模型时创建新的索引 revision 并完成后台重建，再原子切换活动 revision。

Vector Service 查询必须强制注入 `workspace_id` 和 `knowledge_base_id` 过滤，再按距离排序。调用方只能传受支持的结构化过滤字段，不允许传底层数据库表达式。索引类型和参数根据真实数据压测决定，不在设计阶段盲目固定 HNSW/IVFFlat 参数。

Vector Service 自有数据库建议包含：

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
| `control.backend` | `backend_code, backend_type, endpoint_ref, secret_ref, config_json, status` | `backend_code` 唯一；连接信息不返回业务方 |
| `control.logical_index` | `index_code, workspace_id, knowledge_base_id, dimension, distance_metric, active_revision, status` | `(workspace_id,index_code)` 唯一 |
| `control.index_revision` | `logical_index_id, revision, backend_id, physical_index_name, embedding_model, model_version, status, vector_count` | `(logical_index_id,revision)` 唯一 |
| `control.migration_job` | `logical_index_id, source_revision, target_revision, phase, status, checkpoint_json, validation_json` | 同逻辑索引最多一个活动迁移 |
| `store.vector_item` | `revision_id, vector_id, embedding vector(n), metadata_json, content_hash, updated_at` | `(revision_id,vector_id)` 唯一；仅 pgvector 适配器使用 |

`physical_index_name` 只能由服务端生成，不能由 API 调用方指定。若后端切换为 Milvus，`store.vector_item` 不再作为事实来源；事实来源仍是 `agent_platform.knowledge.segment`。重建由 Knowledge Worker 读取分段、调用 Model Gateway 生成向量，再批量写入 Vector Service 的目标 revision；Vector Service 本身不绑定 Embedding 厂商。

内部查询契约示例：

```json
{
  "workspaceId": "019...",
  "knowledgeBaseId": "019...",
  "indexCode": "kb-law-main",
  "indexVersion": "3",
  "vector": [0.012, -0.031],
  "topK": 8,
  "filter": {"documentIds": ["019..."], "status": "active"}
}
```

返回稳定的 `vectorId`、`score`、`segmentId` 和允许公开的 metadata，不返回物理集合名。知识库服务再按 segmentId 从业务库读取正文并做最终权限复核，避免把向量库当作权限事实来源。

### 3.6 工具与外部集成

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
| `integration.endpoint` | `workspace_id, code, base_url, allowed_methods, network_policy_id, secret_ref, status` | `(workspace_id,code)` 唯一 |
| `integration.tool` | `workspace_id, code, name, tool_type, active_revision_id, status` | 工作空间内模型别名唯一，活动指针只允许指向本工具审核通过的修订 |
| `integration.tool_revision` | `workspace_id, tool_id, revision, category_code, description, keywords_json, risk, server_revision_id, remote_name, input_schema, output_schema, content_hash` | `(tool_id,revision)` 唯一，category_code 保存 tool_category 项编码。内容不可变，变更分类、说明或目标需新建修订并重新审核 |
| `integration.tool_review` | `workspace_id, revision_id, decision, reviewer_id, decided_at, reason_code` | 追加审核、停用、撤销事实，按修订及时间索引 |
| `integration.tool_grant` | `workspace_id, subject_type, subject_id, revision_id, scope_json, expires_at, revoked_at` | 按工作空间、主体及修订复核有效期和资源范围，默认拒绝 |
| `integration.openapi_document` | `workspace_id, name, source_object_key, parsed_json, content_hash, status` | 按 hash 检测重复版本 |
| `integration.mcp_server` | `workspace_id, code, active_revision_id, status` | `(workspace_id,code)` 唯一，受控内部服务 |
| `integration.mcp_server_revision` | `workspace_id, server_id, revision, endpoint_id, transport, protocol_version, secret_ref, catalog_hash` | `(server_id,revision)` 唯一，保存受控端点引用与凭据引用，目标变更重新审核 |
| `integration.network_policy` | `workspace_id, name, allowed_hosts, allowed_cidrs, deny_private_network` | 策略变更审计 |

#### 3.6.1 版本策略与执行轨迹（目标设计）

本节是[实施方案 4.7](01-技术选型与实施方案.md)的持久化设计。当前只读样板使用内存候选和调用轨迹，以下表尚未生成迁移。各模块独立建表，跨模块标识不建外键。

| 归属表 | 主要字段 | 约束和恢复用途 |
|---|---|---|
| `agent.agent_tool_policy` | `workspace_id, agent_version_id, mode, allowed_categories_json, candidate_limit, max_calls, timeout_seconds, policy_hash` | 每版本至多一条，缺失时禁用工具。模式为 Manual、Automatic、Hybrid。allowed_categories_json 冻结 tool_category 项编码列表。候选上限 1～32，调用预算 0～8，纳入版本摘要 |
| `agent.agent_dependency` | 固定项记录 `resource_type=tool`、工具 ID、修订 ID 和别名 | 同版本同别名唯一，冻结时检查修订和工作空间。动态分类不展开为永久授权 |
| `runtime.tool_candidate` | `workspace_id, execution_id, alias, revision_id, schema_hash, rank, origin, policy_hash` | `(execution_id,alias)` 唯一。按执行与排名重建候选，origin 区分固定或检索 |
| `runtime.tool_invocation` | `workspace_id, execution_id, round_no, call_id, alias, revision_id, status, error_code, started_at, finished_at, result_ref, trace_id` | `(execution_id,round_no)` 和有效的 `(execution_id,call_id)` 唯一。由平台生成派发记录主键，模型调用 ID 仅用于关联 |

1. Agents 在冻结版本的本地事务写入策略和固定依赖。Tools 独立管理目录、审核和授权。动态发现只选当前有效修订，固定项不可静默跟随最新版本。
2. Runtime 首次调用模型前保存候选及“发现完成”状态，包括空候选。恢复时按原快照校验修订可用性和最新授权，禁止重新搜索替换。新执行才可发现新工具。
3. 派发前本地记录调用意图并扣减预算，事务提交后再访问 MCP。拒绝、超时、取消和失败均记录原因码。调用结果与后续调度状态同事务落库，无法确定外部结果时按第 3.4 节核对。
4. 审计仅保留必要标识和摘要。受限结果独立授权、限期保存，普通日志禁止记录原始参数、提示词、工具返回正文或凭据。外部应用的调用授权不能代替内部工具的资源授权。

### 3.7 发布、开放应用与调用

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
| `publishing.publish_service` | `workspace_id, service_code, name, source_type, source_id, default_version_id, status` | `service_code` 全局唯一或域名空间唯一 |
| `publishing.publish_version` | `publish_id, version_no, source_version_id, input_schema, output_schema, config_snapshot, status` | `(publish_id,version_no)` 唯一；不可变 |
| `publishing.publish_channel` | `publish_version_id, channel, config_json, status` | `(publish_version_id,channel)` 唯一 |
| `publishing.plugin_document` | `publish_version_id, manifest_json, openapi_31_json, openapi_30_json` | `publish_version_id` 唯一 |
| `publishing.mcp_tool` | `publish_version_id, tool_name, description, tool_schema, status` | `tool_name` 唯一 |
| `openapi.application` | `app_code, name, owner_org_id, owner_name, status, network_policy_json` | `app_code` 唯一 |
| `openapi.application_credential` | `app_id, credential_type, key_prefix, secret_hash, expires_at, revoked_at` | `key_prefix` 唯一；仅创建时返回明文 |
| `openapi.application_grant` | `app_id, publish_id, publish_version_id, channel, scope_json, status` | 防重复授权；明确空版本表示跟随默认版本 |
| `openapi.application_quota` | `app_id, publish_id, qps_limit, concurrency_limit, daily_limit, token_limit` | `(app_id,publish_id)` 唯一 |
| `openapi.application_ip_rule` | `app_id, cidr, rule_type, priority` | `(app_id,cidr,rule_type)` 唯一 |
| `openapi.conversation` | `app_id, publish_id, external_user_ref, status, expires_at` | `(app_id,id)` 查询索引 |
| `openapi.conversation_message` | `conversation_id, sequence_no, role, content_ref, token_count` | `(conversation_id,sequence_no)` 唯一 |
| `openapi.callback_config` | `app_id, name, endpoint_id, secret_ref, subscribed_events, status` | 只引用预登记 Endpoint |
| `openapi.callback_delivery` | `execution_id, callback_config_id, event_id, attempt_no, status, next_retry_at, response_code` | `(event_id,attempt_no)` 唯一 |
| `audit.open_call_log` | `execution_id, app_id, publish_version_id, channel, request_id, status, elapsed_ms, client_ip` | 按月分区；多维查询索引 |

幂等约束应落在数据库，而不是只依赖 Redis：

```sql
UNIQUE (workspace_id, caller_type, caller_id, source_type, source_version_id, idempotency_key)
```

P0 固定版本执行要求上述列及 `request_hash` 非空。对校验后的输入和执行选项按约定规范化后计算 SHA-256，不包含跟踪 ID。先尝试插入，唯一键冲突时读取已提交记录并比对摘要，相同返回原执行，不同返回 409。仅插入成功方创建任务和 Outbox，三者同事务。保留期内不得清除去重依据。后续开放入口若支持默认版本，须按应用、服务和请求键持久化首次解析的版本，重试不得随默认指针漂移。

## 4. 课程平台表

### 4.1 身份与组织

课程平台维护自己的 `iam.user_account`、`iam.organization`、`iam.role`、`iam.role_permission`。它们由学校主数据同步，但授权和状态由课程平台独立使用，智能体平台停机不影响登录后的课程业务。

### 4.2 课程建设

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
| `course.category` | `org_id, parent_id, name, sort_order, status` | 同父节点名称可唯一；防循环 |
| `course.course_info` | `org_id, category_id, code, title, owner_id, current_version_id, published_version_id, status` | `(org_id,code)` 唯一 |
| `course.course_version` | `course_id, version_no, title, summary, description_json, cover_file_id, status` | `(course_id,version_no)` 唯一 |
| `course.course_teacher` | `course_id, user_id, role_code` | `(course_id,user_id,role_code)` 唯一 |
| `course.chapter` | `course_version_id, parent_id, title, sort_order, path, status` | 父子必须同版本；`path` 支持树查询 |
| `course.content_block` | `chapter_id, block_type, content_json, sort_order, status` | `(chapter_id,sort_order)` 索引 |
| `course.course_resource` | `course_version_id, chapter_id, resource_id, resource_file_id, sort_order` | 固定到具体文件版本；引用唯一 |

`course_info` 是稳定入口，`course_version` 是内容快照。学生始终读取 `published_version_id`，教师编辑 `current_version_id` 对应的草稿，避免编辑过程影响已发布课程。

### 4.3 资源与文件

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
| `resource.category` | `org_id, parent_id, name, sort_order, status` | 分类树防循环 |
| `resource.resource_info` | `org_id, category_id, title, owner_id, resource_type, visibility, status` | 按组织、分类、类型和状态索引 |
| `resource.file_object` | `bucket, object_key, original_name, mime_type, size_bytes, sha256, storage_status, scan_status` | `(bucket,object_key)` 唯一；sha256 索引 |
| `resource.resource_file` | `resource_id, file_object_id, version_no, variant, source_file_id, status` | `(resource_id,version_no,variant)` 唯一 |
| `resource.tag` | `org_id, name` | `(org_id,name)` 唯一 |
| `resource.resource_tag` | `resource_id, tag_id` | 组合主键 |
| `resource.share` | `resource_id, subject_type, subject_id, permission, expires_at` | 授权元组唯一 |
| `resource.preview_job` | `resource_file_id, job_type, status, attempt_count, output_file_id, error_code` | 待处理部分索引 |
| `audit.resource_access_log` | `resource_id, resource_file_id, user_id, action, client_ip` | 按月分区 |

删除资源时先标记删除并阻止新引用；只有不存在发布版本引用、审核中引用和保留期要求时，后台回收任务才能删除对象。原文件和预览派生文件分别记录，不能覆盖原文件。

### 4.4 审核与发布

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
| `course.review_request` | `course_version_id, submitted_by, status, submitted_at, current_step` | 一个版本同一时刻最多一个活动审核 |
| `course.review_action` | `review_request_id, step_no, reviewer_id, decision, comment, acted_at` | 审核历史不可修改 |
| `course.publish_record` | `course_id, course_version_id, action, operator_id, effective_at` | 发布/下架历史不可修改 |

建议状态流：

```text
draft -> in_review -> approved -> published -> archived
               \-> rejected -> draft
published -> unpublished -> archived
```

状态切换必须在事务内完成，并写 `publish_record`/审计事件。不能通过普通更新接口任意设置状态。

### 4.5 学习与统计

| 表 | 核心字段 | 关键约束/索引 |
|---|---|---|
| `learning.course_member` | `course_id, user_id, source, status, joined_at` | `(course_id,user_id)` 唯一 |
| `learning.favorite` | `course_id, user_id, created_at` | `(course_id,user_id)` 唯一 |
| `learning.event` | `event_id, user_id, course_id, course_version_id, chapter_id, resource_id, event_type, position_sec, duration_sec, occurred_at, received_at` | `event_id` 唯一；按月分区 |
| `learning.progress` | `user_id, course_id, course_version_id, chapter_id, resource_key, position_sec, progress, completed_at, last_at` | 规范化 `resource_key` 后建立唯一约束 |
| `learning.course_stat_daily` | `stat_date, course_id, learner_count, view_count, completion_count, learning_seconds` | `(stat_date,course_id)` 唯一 |
| `learning.resource_stat_daily` | `stat_date, resource_id, view_count, download_count, learning_seconds` | `(stat_date,resource_id)` 唯一 |

`learning.event` 是追加式事实，`learning.progress` 是可重建的当前状态。客户端重复上报使用 `event_id` 去重；服务端校验课程成员、已发布版本和位置范围。统计表由 Worker 增量聚合，不在页面查询时扫描全部事件。

空资源维度不要依赖多列 NULL 唯一约束。建议生成稳定 `resource_key`：章节本身用 `chapter:{id}`，具体资源用 `resource:{id}`，再建立：

```sql
UNIQUE (user_id, course_id, course_version_id, chapter_id, resource_key)
```

## 5. 主要关系

```mermaid
erDiagram
    WORKSPACE ||--o{ AGENT_INFO : owns
    AGENT_INFO ||--o{ AGENT_VERSION : versions
    WORKSPACE ||--o{ WORKFLOW_INFO : owns
    WORKFLOW_INFO ||--|| WORKFLOW_DRAFT : has
    WORKFLOW_INFO ||--o{ WORKFLOW_VERSION : versions
    WORKFLOW_VERSION ||--o{ WORKFLOW_RUN : executes
    WORKFLOW_RUN ||--o{ NODE_RUN : contains
    NODE_RUN ||--o{ NODE_ATTEMPT : retries
    WORKFLOW_RUN ||--o{ RUN_EVENT : emits
    KNOWLEDGE_BASE ||--o{ DOCUMENT : contains
    DOCUMENT ||--o{ DOCUMENT_VERSION : versions
    DOCUMENT_VERSION ||--o{ SEGMENT : splits
    SEGMENT ||--|| EMBEDDING : indexed_as
    PUBLISH_SERVICE ||--o{ PUBLISH_VERSION : releases
    PUBLISH_VERSION ||--o{ PUBLISH_CHANNEL : exposes
    APPLICATION ||--o{ APPLICATION_GRANT : receives
    PUBLISH_SERVICE ||--o{ APPLICATION_GRANT : authorizes
```

```mermaid
erDiagram
    CATEGORY ||--o{ COURSE_INFO : categorizes
    COURSE_INFO ||--o{ COURSE_VERSION : versions
    COURSE_VERSION ||--o{ CHAPTER : contains
    CHAPTER ||--o{ CONTENT_BLOCK : contains
    COURSE_VERSION ||--o{ COURSE_RESOURCE : references
    RESOURCE_INFO ||--o{ RESOURCE_FILE : versions
    RESOURCE_FILE }o--|| FILE_OBJECT : stored_as
    RESOURCE_INFO ||--o{ COURSE_RESOURCE : used_by
    COURSE_VERSION ||--o{ REVIEW_REQUEST : reviewed_by
    COURSE_INFO ||--o{ COURSE_MEMBER : enrolls
    COURSE_INFO ||--o{ LEARNING_PROGRESS : tracks
```

## 6. 关键索引与分区

### 6.1 必备索引模式

- 所有外键列显式建索引；PostgreSQL 不会自动为外键创建索引。
- 列表页：`(workspace_id, status, updated_at desc, id)` 或 `(org_id, status, updated_at desc, id)`。
- 任务领取：对 `status in ('queued','retry')` 建 `(available_at,id)` 部分索引。
- 运行查询：`(workspace_id, created_at desc)`、`(source_version_id, created_at desc)`、`execution_id`。
- 事件补读：`(run_id, seq)` 唯一索引。
- 开放审计：`(app_id, created_at desc)`、`(publish_version_id, created_at desc)`、`request_id`。
- 学习事件：`(user_id, course_id, occurred_at desc)` 和 `(course_id, occurred_at)`。
- 软删除唯一键采用 `where deleted_at is null` 的部分唯一索引。

示例：

```sql
CREATE INDEX ix_workflow_task_ready
ON runtime.workflow_task (available_at, id)
WHERE status IN ('queued', 'retry');

CREATE UNIQUE INDEX ux_workflow_code_active
ON workflow.workflow_info (workspace_id, code)
WHERE deleted_at IS NULL;
```

### 6.2 分区候选

第一版只对确定为大体量且追加写的表按月分区：

- `runtime.run_event`
- `audit.open_call_log`
- `audit.resource_access_log`
- `learning.event`
- `model_gateway.model_call`（达到阈值后）

不要过早给所有表分区。上线前用容量模型确定分区保留时长，并保证跨月唯一键、清理、归档和备份流程经过验证。

## 7. 一致性和事务边界

| 场景 | 事务规则 |
|---|---|
| 生成源版本 | Agents 或 Workflows 在本模块事务写不可变版本、依赖清单和本地 Outbox |
| 发布与回滚 | Publishing 通过契约核验已提交的源版本，再在本地事务写发布记录、按预期旧值切换指针并写本地 Outbox。冲突时回滚本次发布，保留源版本 |
| 提交/审核/发布课程 | 状态校验、审核记录、发布指针和 Outbox 同事务 |
| 完成文件上传 | 校验对象摘要后落库；对象与数据库无法做分布式事务，用状态机和回收任务补偿 |
| 创建执行任务 | 幂等记录、execution、workflow_task、Outbox 同事务 |
| 消费消息 | 先用 Inbox 去重，再执行业务并提交；成功后 ACK |
| 向量入库 | 分段为事实，Embedding 为可重建索引；失败进入 index_job 重试 |

跨数据库不做分布式事务。公共主数据通过带版本的同步事件或学校接口分别落入两库，允许短暂最终一致，必须可重放和对账。

## 8. 数据保留初始建议

以下只是初始值，需由学校确认：

| 数据 | 在线保留 | 后续处理 |
|---|---:|---|
| 工作流节点详细事件 | 90 天 | 脱敏归档或删除 |
| 开放 API/MCP 审计 | 180 天 | 按安全制度归档 |
| 调试快照和临时产物 | 7～30 天 | 自动清理 |
| 回调投递明细 | 90 天 | 保留最终状态摘要 |
| 学习原始事件 | 1 年 | 归档；汇总长期保留 |
| 发布版本、审核记录 | 长期 | 被引用期间不得删除 |
| 原始课程资源 | 课程和法规要求期间 | 延迟回收且检查引用 |

## 9. DDL 评审清单

在生成正式迁移脚本时逐表检查：

- 主键、外键、唯一约束、检查约束和外键删除行为是否明确。
- 隔离键是否存在且进入唯一约束和主要索引。
- 状态是否只能通过领域命令合法迁移。
- JSONB 中是否混入本应可约束、可索引的关键字段。
- 密钥、个人信息和模型输入输出是否有加密、脱敏、授权和保留策略。
- 大表是否有容量估算、分区、归档和删除方案。
- 每个队列消费者是否有 Inbox/业务幂等规则。
- 文件/向量等非事务资源是否有失败补偿和孤儿清理任务。
- 发布版本、课程版本和运行记录是否能支持审计及恢复。
- 迁移是否提供向前执行、数据校验和可操作的回退方案。
